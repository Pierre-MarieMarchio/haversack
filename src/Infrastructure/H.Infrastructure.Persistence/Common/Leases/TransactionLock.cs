using System.Globalization;
using Haversack.Infrastructure.Core.Common.Saving.Tracking;
using Haversack.Infrastructure.Persistence.Common.Contexts;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Haversack.Infrastructure.Persistence.Common.Leases;

internal sealed class TransactionLock(AppDbContext context, IEnumerable<IAggregateFlusher> trackers)
{
    internal static readonly TimeSpan WaitLimit = TimeSpan.FromSeconds(10);

    private const string _committed = "committed";
    private const string _inProgress = "in progress";

    internal async Task<T> RunExclusivelyAsync<T>(
        long key,
        Func<CancellationToken, Task<T>> work,
        CancellationToken cancellationToken)
    {
        bool retrying = false;
        bool committedUnheard = false;
        string transaction = string.Empty;

        T result = await context.Database.CreateExecutionStrategy().ExecuteInTransactionAsync(
            async token =>
            {
                if (retrying)
                {
                    ForgetTheFailedAttempt();
                }

                retrying = true;

                await AcquireAsync(key, token);
                transaction = await ReadTransactionIdAsync(token);

                return await work(token);
            },
            async token => committedUnheard = await HasCommittedAsync(key, transaction, token),
            cancellationToken);

        if (committedUnheard)
        {
            // The failed commit handed the events back to their aggregates, and this save publishes them. The write
            // stands, so a cancelled request must not drop them.
            await context.SaveChangesAsync(CancellationToken.None);
        }

        return result;
    }

    private void ForgetTheFailedAttempt()
    {
        context.ChangeTracker.Clear();

        foreach (var tracker in trackers)
        {
            tracker.Clear();
        }
    }

    private async Task AcquireAsync(long key, CancellationToken cancellationToken)
    {
        string timeout = string.Create(CultureInfo.InvariantCulture, $"{(long)WaitLimit.TotalMilliseconds}ms");

        await context.Database.ExecuteSqlAsync($"SELECT set_config('lock_timeout', {timeout}, true)", cancellationToken);

        try
        {
            await context.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({key})", cancellationToken);
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.LockNotAvailable)
        {
            throw new TransactionLockTimeoutException(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"The transaction lock was not obtained within {WaitLimit.TotalSeconds:0} seconds."),
                exception);
        }
    }

    // A committed or aborted transaction never changes again, so only one still running is worth waiting for.
    private async Task<bool> HasCommittedAsync(long key, string transaction, CancellationToken cancellationToken)
    {
        string status = await ReadStatusAsync(transaction, cancellationToken);

        while (status == _inProgress)
        {
            await WaitForTheHolderAsync(key, cancellationToken);
            status = await ReadStatusAsync(transaction, cancellationToken);
        }

        return status == _committed;
    }

    private async Task WaitForTheHolderAsync(long key, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            await AcquireAsync(key, cancellationToken);
        }
        catch (TransactionLockTimeoutException)
        {
            // Not a refusal here: the write may have landed, and the key may be held by a later transaction. The
            // caller reads the status again.
        }
    }

    private Task<string> ReadTransactionIdAsync(CancellationToken cancellationToken) =>
        context.Database
            .SqlQuery<string>($"SELECT pg_current_xact_id()::text AS \"Value\"")
            .SingleAsync(cancellationToken);

    private Task<string> ReadStatusAsync(string transaction, CancellationToken cancellationToken) =>
        context.Database
            .SqlQuery<string>($"SELECT pg_xact_status({transaction}::xid8) AS \"Value\"")
            .SingleAsync(cancellationToken);
}
