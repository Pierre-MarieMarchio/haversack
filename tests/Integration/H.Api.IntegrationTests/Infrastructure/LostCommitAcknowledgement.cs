using System.Data.Common;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Haversack.Api.IntegrationTests.Infrastructure;

public enum LostCommit
{
    AfterItLanded,
    BeforeItLanded,
}

public sealed class LostCommitAcknowledgement(string table, LostCommit lost = LostCommit.AfterItLanded)
{
    private DbTransaction? _armed;
    private int _fired;

    public IInterceptor[] Interceptors => [new Inserts(this), new Commits(this)];

    public bool Fired => Volatile.Read(ref _fired) == 1;

    private void Arm(DbCommand command)
    {
        if (command.Transaction is { } transaction && InsertsInto(command))
        {
            Interlocked.CompareExchange(ref _armed, transaction, null);
        }
    }

    // Struck before EF learns of the commit, as a lost reply would be: TransactionCommittedAsync would only fire once
    // the domain events had been published.
    private async Task StrikeAsync(DbTransaction committing, CancellationToken cancellationToken)
    {
        if (!ReferenceEquals(committing, Volatile.Read(ref _armed)) || Interlocked.Exchange(ref _fired, 1) == 1)
        {
            return;
        }

        if (lost is LostCommit.AfterItLanded)
        {
            await committing.CommitAsync(cancellationToken);
        }

        throw DatabaseServer.TransientFault();
    }

    private bool InsertsInto(DbCommand command) =>
        Regex.IsMatch(
            command.CommandText,
            $@"\bINSERT\b[^;]*\b{table}\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
            TimeSpan.FromSeconds(1));

    private sealed class Inserts(LostCommitAcknowledgement fault) : DbCommandInterceptor
    {
        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            fault.Arm(command);

            return ValueTask.FromResult(result);
        }

        public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            fault.Arm(command);

            return ValueTask.FromResult(result);
        }
    }

    private sealed class Commits(LostCommitAcknowledgement fault) : DbTransactionInterceptor
    {
        public override async ValueTask<InterceptionResult> TransactionCommittingAsync(
            DbTransaction transaction,
            TransactionEventData eventData,
            InterceptionResult result,
            CancellationToken cancellationToken = default)
        {
            await fault.StrikeAsync(transaction, cancellationToken);

            return result;
        }
    }
}
