using System.Data.Common;
using System.Net;
using System.Net.Http.Json;
using Haversack.Api.Features.Spaces.Contracts.Requests;
using Haversack.Api.Features.Spaces.Contracts.Responses;
using Haversack.Api.IntegrationTests.Infrastructure;
using Haversack.Application.Features.Spaces.Ports.SpaceLimitLock;
using Haversack.Application.Features.Spaces.Ports.SpaceUsageQueries;
using Haversack.Domain.Core.Common.Primitives;
using Haversack.Infrastructure.Persistence.Common.Contexts;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;
using Xunit;

namespace Haversack.Api.IntegrationTests.Features.Spaces;

public sealed class SpaceLimitTests(ApiFixture fixture) : IntegrationTestBase(fixture)
{
    private const string _route = "/api/v1/spaces";

    private const string _limitRoute = _route + "/limit";

    private static readonly TimeSpan _cap = TimeSpan.FromSeconds(30);

    [Fact]
    public async Task TheFourthSpace_Answers409LimitReached_AndIsNotWritten()
    {
        var (client, _, session) = await SignInAsync();
        await CreateSpacesAsync(client, 3);

        using var response = await PostSpaceAsync(client);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await ApiJson.ReadProblemAsync(response, TestToken)).Code.ShouldBe("space.limitReached");
        (await CountSpacesOfAsync(session.UserId)).ShouldBe(3);
    }

    [Fact]
    public async Task AFullAccount_DoesNotStopAnother()
    {
        var (full, _, _) = await SignInAsync("full");
        var (other, _, _) = await SignInAsync("other");
        await CreateSpacesAsync(full, 3);

        using var response = await PostSpaceAsync(other);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    [Fact]
    public async Task TwoCreationsAtOnce_AtTwoSpacesOfThree_GiveOne201AndOne409()
    {
        var (client, _, session) = await SignInAsync();
        await CreateSpacesAsync(client, 2);
        int counted = 0;

        await using var host = HostWith(services => HoldEveryCountUntil(services, async cancellationToken =>
        {
            Interlocked.Increment(ref counted);
            await WaitUntilAsync(
                async () => Volatile.Read(ref counted) == 2 || await IsAnyLockAwaitedAsync(),
                cancellationToken);
        }));
        using var caller = AsSameCaller(host, client);

        var responses = await Task.WhenAll(PostSpaceAsync(caller), PostSpaceAsync(caller));

        responses.Select(response => response.StatusCode)
            .ShouldBe([HttpStatusCode.Created, HttpStatusCode.Conflict], ignoreOrder: true);
        (await CountSpacesOfAsync(session.UserId)).ShouldBe(3);

        foreach (var response in responses)
        {
            response.Dispose();
        }
    }

    [Fact]
    public async Task TheStarterFolders_AreThereWhenTheCreationAnswers_WithAPoolOfOneConnection()
    {
        var (client, _, _) = await SignInAsync();
        var connectionString = new DbConnectionStringBuilder { ConnectionString = Fixture.ConnectionString };
        connectionString["Timeout"] = "3";
        await using var host = Fixture.Factory.WithWebHostBuilder(builder => builder
            .UseSetting("ConnectionStrings:Default", connectionString.ConnectionString)
            .UseSetting("Database:MaxPoolSize", "1"));
        using var caller = AsSameCaller(host, client);

        var space = await CreatedSpaceAsync(await PostSpaceAsync(caller));

        (await CountFoldersOfAsync(space)).ShouldBe(5);
    }

    [Fact]
    public async Task WhileTheAccountsLockIsHeldPastTheWaitLimit_TheCreationAnswers409LimitBusy_AndWritesNothing()
    {
        var (client, _, session) = await SignInAsync();

        await WhileTheLockIsHeldAsync(session.UserId, async () =>
        {
            using var response = await PostSpaceAsync(client).WaitAsync(_cap, TestToken);

            response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
            (await ApiJson.ReadProblemAsync(response, TestToken)).Code.ShouldBe("space.limitBusy");
            (await CountSpacesOfAsync(session.UserId)).ShouldBe(0);
        });
    }

    [Fact]
    public async Task WhileAnotherAccountsLockIsHeld_TheCreationAnswers201()
    {
        var (_, _, held) = await SignInAsync("held");
        var (other, _, _) = await SignInAsync("other");

        await WhileTheLockIsHeldAsync(held.UserId, async () =>
        {
            using var response = await PostSpaceAsync(other).WaitAsync(_cap, TestToken);

            response.StatusCode.ShouldBe(HttpStatusCode.Created);
        });
    }

    [Fact]
    public async Task ATransientFaultOnTheFirstAttempt_LeavesOneSpaceWithItsFolders()
    {
        var (client, _, session) = await SignInAsync();
        var fault = new FirstSpaceInsertFault();
        await using var host = HostWith(services =>
            services.ConfigureDbContext<AppDbContext>(options => options.AddInterceptors(fault)));
        using var caller = AsSameCaller(host, client);

        var space = await CreatedSpaceAsync(await PostSpaceAsync(caller));

        fault.Attempts.ShouldBe(2);
        (await CountSpacesOfAsync(session.UserId)).ShouldBe(1);
        (await CountFoldersOfAsync(space)).ShouldBe(5);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public async Task ACommitThatLandedUnheard_Answers201WithOneMoreSpace_AndReplaysItUnderTheSameKey(int held)
    {
        var (client, _, session) = await SignInAsync();
        await CreateSpacesAsync(client, held);
        var fault = new LostCommitAcknowledgement("Spaces");
        await using var host = HostWith(services =>
            services.ConfigureDbContext<AppDbContext>(options => options.AddInterceptors(fault.Interceptors)));
        using var caller = AsSameCaller(host, client);
        string key = Guid.NewGuid().ToString();

        var space = await CreatedSpaceAsync(await PostSpaceAsync(caller, key));
        var replayed = await CreatedSpaceAsync(await PostSpaceAsync(caller, key));

        fault.Fired.ShouldBeTrue();
        replayed.ShouldBe(space);
        (await CountSpacesOfAsync(session.UserId)).ShouldBe(held + 1);
        (await CountFoldersOfAsync(space)).ShouldBe(5);
    }

    [Fact]
    public async Task TheLimit_CountsTheCallersSpaces_FromNoneToTwo()
    {
        var (client, _, _) = await SignInAsync();

        var none = await ReadLimitAsync(client);
        await CreateSpacesAsync(client, 2);
        var two = await ReadLimitAsync(client);

        none.ShouldBe(new SpaceLimitResponse(0, 3));
        two.ShouldBe(new SpaceLimitResponse(2, 3));
    }

    [Fact]
    public async Task TheLimit_CountsNoSpaceOfAnotherAccount()
    {
        var (other, _, _) = await SignInAsync("other");
        var (client, _, _) = await SignInAsync("newcomer");
        await CreateSpacesAsync(other, 2);

        var limit = await ReadLimitAsync(client);

        limit.ShouldBe(new SpaceLimitResponse(0, 3));
    }

    [Fact]
    public async Task TheLimit_IsTheConfiguredOne()
    {
        var (client, _, _) = await SignInAsync();
        await using var host = Fixture.Factory.WithWebHostBuilder(builder => builder
            .UseSetting("Spaces:MaxActiveSpaces", "5"));
        using var caller = AsSameCaller(host, client);

        var limit = await ReadLimitAsync(caller);

        limit.ShouldBe(new SpaceLimitResponse(0, 5));
    }

    [Fact]
    public async Task WithoutAnAccount_TheLimitAnswers401()
    {
        using var response = await CreateClient().GetAsync(new Uri(_limitRoute, UriKind.Relative), TestToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    private static Task<HttpResponseMessage> PostSpaceAsync(HttpClient client, string? idempotencyKey = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, new Uri(_route, UriKind.Relative))
        {
            Content = JsonContent.Create(new CreateSpaceRequest("Alpha", null, null, "CAMPAIGN")),
        };

        if (idempotencyKey is not null)
        {
            request.Headers.Add("Idempotency-Key", idempotencyKey);
        }

        return client.SendAsync(request, TestToken);
    }

    private static async Task<SpaceLimitResponse> ReadLimitAsync(HttpClient client)
    {
        using var response = await client.GetAsync(new Uri(_limitRoute, UriKind.Relative), TestToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        return await ApiJson.ReadAsync<SpaceLimitResponse>(response, TestToken);
    }

    private static async Task<Guid> CreatedSpaceAsync(HttpResponseMessage response)
    {
        using (response)
        {
            response.StatusCode.ShouldBe(HttpStatusCode.Created);

            return (await ApiJson.ReadAsync<SpaceResponse>(response, TestToken)).Id;
        }
    }

    private static async Task CreateSpacesAsync(HttpClient client, int count)
    {
        for (int created = 0; created < count; created++)
        {
            await CreatedSpaceAsync(await PostSpaceAsync(client));
        }
    }

    private async Task WhileTheLockIsHeldAsync(Guid ownerId, Func<Task> act)
    {
        await using var scope = Fixture.Factory.Services.CreateAsyncScope();
        var taken = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task holder = scope.ServiceProvider.GetRequiredService<ISpaceLimitLock>().RunExclusivelyAsync(
            UserId.Create(ownerId),
            async token =>
            {
                taken.SetResult();
                await release.Task.WaitAsync(token);

                return 0;
            },
            TestToken);

        try
        {
            await taken.Task.WaitAsync(_cap, TestToken);
            await act();
        }
        finally
        {
            release.SetResult();
            // The holder ends before its scope is disposed, without replacing the failure of an assertion.
            await holder.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }

        await holder;
    }

    private WebApplicationFactory<Program> HostWith(Action<IServiceCollection> configure) =>
        Fixture.Factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(configure));

    private static HttpClient AsSameCaller(WebApplicationFactory<Program> host, HttpClient signedIn)
    {
        var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = signedIn.DefaultRequestHeaders.Authorization;

        return client;
    }

    private static void HoldEveryCountUntil(IServiceCollection services, Func<CancellationToken, Task> reached)
    {
        var queries = services.Single(descriptor => descriptor.ServiceType == typeof(ISpaceUsageQueries)).ImplementationType!;

        services.Replace(ServiceDescriptor.Scoped<ISpaceUsageQueries>(provider => new HeldSpaceUsageQueries(
            (ISpaceUsageQueries)ActivatorUtilities.CreateInstance(provider, queries),
            reached)));
    }

    private async Task<bool> IsAnyLockAwaitedAsync() =>
        await Database.CountAsync(DatabaseServer.LockWaitersSql, TestToken) > 0;

    private static async Task WaitUntilAsync(Func<Task<bool>> reached, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(_cap);

        while (!await reached())
        {
            await Task.Delay(TimeSpan.FromMilliseconds(100), timeout.Token);
        }
    }

    private Task<int> CountSpacesOfAsync(Guid ownerId) =>
        Database.CountAsync($"""SELECT COUNT(*) FROM spaces."Spaces" WHERE "OwnerId" = '{ownerId}'""", TestToken);

    private Task<int> CountFoldersOfAsync(Guid spaceId) =>
        Database.CountAsync($"""SELECT COUNT(*) FROM library."Folders" WHERE "SpaceId" = '{spaceId}'""", TestToken);

    private sealed class HeldSpaceUsageQueries(ISpaceUsageQueries queries, Func<CancellationToken, Task> reached)
        : ISpaceUsageQueries
    {
        public async Task<int> CountActiveForOwnerAsync(UserId ownerId, CancellationToken cancellationToken = default)
        {
            int active = await queries.CountActiveForOwnerAsync(ownerId, cancellationToken);
            await reached(cancellationToken);

            return active;
        }
    }

    private sealed class FirstSpaceInsertFault : DbCommandInterceptor
    {
        private int _attempts;

        public int Attempts => Volatile.Read(ref _attempts);

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("INSERT INTO spaces.\"Spaces\"", StringComparison.Ordinal)
                && Interlocked.Increment(ref _attempts) == 1)
            {
                throw DatabaseServer.TransientFault();
            }

            return ValueTask.FromResult(result);
        }
    }
}
