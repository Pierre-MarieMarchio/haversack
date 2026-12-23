using System.Data.Common;
using Haversack.Api.IntegrationTests.Infrastructure;
using Haversack.Application.Core.Common.Ports;
using Haversack.Application.Features.Files.Ports.OwnerQuotaLock;
using Haversack.Domain.Core.Common.Primitives;
using Haversack.Domain.Features.Files.Model.ValueObjects;
using Haversack.Domain.Features.Spaces.Model.Entities;
using Haversack.Domain.Features.Spaces.Model.Events;
using Haversack.Domain.Features.Spaces.Model.ValueObjects;
using Haversack.Domain.Features.Spaces.Repositories;
using Haversack.Infrastructure.Persistence.Common.Contexts;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace Haversack.Api.IntegrationTests.Features.Spaces;

public sealed class UnacknowledgedCommitTests(ApiFixture fixture) : IntegrationTestBase(fixture)
{
    private static readonly FileCategory _document = FileCategory.Create("document");
    private static readonly TimeSpan _cap = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan _shorterThanTheWaitLimit = TimeSpan.FromSeconds(5);

    private readonly UserId _owner = UserId.Create(Guid.CreateVersion7());

    [Fact]
    public async Task ACommitThatLandedUnheard_ReturnsTheResultOfTheWork_AndPublishesItsEventOnce()
    {
        var fault = new LostCommitAcknowledgement("Spaces");
        await using var host = HostWith(fault.Interceptors);

        var space = await CreateUnderTheLockAsync(host);

        fault.Fired.ShouldBeTrue();
        await ShouldBeTheOnlySpaceAsync(host, space);
    }

    [Fact]
    public async Task ACommitThatLandedUnheard_IsConfirmedWithoutWaitingForTheNextHolderOfTheKey()
    {
        var fault = new LostCommitAcknowledgement("Spaces");
        await using var host = HostWith(fault.Interceptors);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task<int>? next = null;

        try
        {
            var space = await CreateUnderTheLockAsync(host, async () =>
            {
                next = HoldTheKeyAsync(new TaskCompletionSource(), release.Task);
                await WaitForALockWaiterAsync();
            }).WaitAsync(_shorterThanTheWaitLimit, TestToken);

            fault.Fired.ShouldBeTrue();
            next!.IsCompleted.ShouldBeFalse("the next holder still has the key.");
            await ShouldBeTheOnlySpaceAsync(host, space);
        }
        finally
        {
            release.SetResult();
        }

        await next;
    }

    [Fact]
    public async Task ACommitThatNeverLanded_RunsTheWorkAgain()
    {
        var fault = new LostCommitAcknowledgement("Spaces", LostCommit.BeforeItLanded);
        await using var host = HostWith(fault.Interceptors);
        int attempts = 0;

        var space = await CreateUnderTheLockAsync(host, () =>
        {
            attempts++;

            return Task.CompletedTask;
        });

        attempts.ShouldBe(2);
        await ShouldBeTheOnlySpaceAsync(host, space);
    }

    [Fact]
    public async Task ATransactionStillInProgress_IsWaitedForBehindItsKey_BeforeItIsReadAgain()
    {
        var fault = new LostCommitAcknowledgement("Spaces");
        await using var host = HostWith([.. fault.Interceptors, new StatusReadsInProgress(times: 1)]);
        var taken = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task<int>? next = null;

        var creation = CreateUnderTheLockAsync(host, async () =>
        {
            next = HoldTheKeyAsync(taken, release.Task);
            await WaitForALockWaiterAsync();
        });

        try
        {
            await taken.Task.WaitAsync(_cap, TestToken);
            await WaitForALockWaiterAsync();

            creation.IsCompleted.ShouldBeFalse();
        }
        finally
        {
            release.SetResult();
        }

        await ShouldBeTheOnlySpaceAsync(host, await creation);
        await next!;
    }

    [Fact]
    public async Task ATransactionStillInProgress_WhoseKeyIsKeptPastTheWaitLimit_IsReadAgain_AndNotAnsweredBusy()
    {
        var fault = new LostCommitAcknowledgement("Spaces");
        await using var host = HostWith([.. fault.Interceptors, new StatusReadsInProgress(times: 1)]);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task<int>? next = null;

        try
        {
            var space = await CreateUnderTheLockAsync(host, async () =>
            {
                next = HoldTheKeyAsync(new TaskCompletionSource(), release.Task);
                await WaitForALockWaiterAsync();
            }).WaitAsync(_cap, TestToken);

            next!.IsCompleted.ShouldBeFalse("the next holder still has the key.");
            await ShouldBeTheOnlySpaceAsync(host, space);
        }
        finally
        {
            release.SetResult();
        }

        await next;
    }

    [Fact]
    public async Task ACancelledRequest_StopsWaitingForATransactionThatStaysInProgress()
    {
        var fault = new LostCommitAcknowledgement("Spaces");
        var statusReads = new StatusReadsInProgress(times: int.MaxValue);
        await using var host = HostWith([.. fault.Interceptors, statusReads]);
        using var request = CancellationTokenSource.CreateLinkedTokenSource(TestToken);

        var creation = CreateUnderTheLockAsync(host, request: request.Token);
        await WaitUntilAsync(() => Task.FromResult(statusReads.Count >= 3));
        await request.CancelAsync();

        await Should.ThrowAsync<OperationCanceledException>(() => creation.WaitAsync(_cap, TestToken));
    }

    [Fact]
    public async Task ARequestCancelledOnceTheCommitIsConfirmed_StillPublishesItsEvent()
    {
        var fault = new LostCommitAcknowledgement("Spaces");
        using var request = CancellationTokenSource.CreateLinkedTokenSource(TestToken);
        await using var host = HostWith([.. fault.Interceptors, new CancelOnceTheStatusIsRead(request)]);

        var space = await CreateUnderTheLockAsync(host, request: request.Token);

        request.IsCancellationRequested.ShouldBeTrue();
        await ShouldBeTheOnlySpaceAsync(host, space);
    }

    private WebApplicationFactory<Program> HostWith(IInterceptor[] interceptors) =>
        Fixture.Factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(
            services => services.ConfigureDbContext<AppDbContext>(options => options.AddInterceptors(interceptors))));

    private async Task<Guid> CreateUnderTheLockAsync(
        WebApplicationFactory<Program> host,
        Func<Task>? beforeTheCommit = null,
        CancellationToken? request = null)
    {
        await using var scope = host.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;

        return await services.GetRequiredService<IOwnerQuotaLock>().RunExclusivelyAsync(
            _owner,
            _document,
            async token =>
            {
                var space = Space.Create(_owner, SpaceType.Campaign, new SpaceContent("Alpha", null, null), Clock.GetUtcNow());
                services.GetRequiredService<ISpaceRepository>().Add(space);
                await services.GetRequiredService<IUnitOfWork>().SaveChangesAsync(token);

                if (beforeTheCommit is not null)
                {
                    await beforeTheCommit();
                }

                return space.Id;
            },
            request ?? TestToken);
    }

    private async Task<int> HoldTheKeyAsync(TaskCompletionSource taken, Task release)
    {
        await using var scope = Fixture.Factory.Services.CreateAsyncScope();

        return await scope.ServiceProvider.GetRequiredService<IOwnerQuotaLock>().RunExclusivelyAsync(
            _owner,
            _document,
            async token =>
            {
                taken.SetResult();
                await release.WaitAsync(token);

                return 0;
            },
            TestToken);
    }

    private Task WaitForALockWaiterAsync() =>
        WaitUntilAsync(async () => await Database.CountAsync(DatabaseServer.LockWaitersSql, TestToken) > 0);

    private static async Task WaitUntilAsync(Func<Task<bool>> reached)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestToken);
        timeout.CancelAfter(_cap);

        while (!await reached())
        {
            await Task.Delay(TimeSpan.FromMilliseconds(100), timeout.Token);
        }
    }

    private async Task ShouldBeTheOnlySpaceAsync(WebApplicationFactory<Program> host, Guid spaceId)
    {
        (await Database.CountAsync(
                $"""SELECT COUNT(*) FROM spaces."Spaces" WHERE "OwnerId" = '{_owner.Value}'""",
                TestToken))
            .ShouldBe(1);
        host.Services.GetRequiredService<RecordedDomainEvents>().Of<SpaceCreatedDomainEvent>()
            .Count.ShouldBe(1);
        (await Database.CountAsync(
                $"""SELECT COUNT(*) FROM library."Folders" WHERE "SpaceId" = '{spaceId}'""",
                TestToken))
            .ShouldBe(5);
    }

    private sealed class CancelOnceTheStatusIsRead(CancellationTokenSource request) : DbCommandInterceptor
    {
        public override async ValueTask<InterceptionResult> DataReaderClosingAsync(
            DbCommand command,
            DataReaderClosingEventData eventData,
            InterceptionResult result)
        {
            if (command.CommandText.Contains("pg_xact_status", StringComparison.Ordinal))
            {
                await request.CancelAsync();
            }

            return result;
        }
    }

    private sealed class StatusReadsInProgress(int times) : DbCommandInterceptor
    {
        private int _reads;

        public int Count => Volatile.Read(ref _reads);

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("pg_xact_status", StringComparison.Ordinal)
                && Interlocked.Increment(ref _reads) <= times)
            {
                command.CommandText = "SELECT 'in progress' AS \"Value\"";
            }

            return ValueTask.FromResult(result);
        }
    }
}
