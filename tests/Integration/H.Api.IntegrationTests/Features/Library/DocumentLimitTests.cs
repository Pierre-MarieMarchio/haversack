using System.Net;
using System.Net.Http.Json;
using Haversack.Api.Features.Library.Contracts.Requests;
using Haversack.Api.Features.Spaces.Contracts.Requests;
using Haversack.Api.Features.Spaces.Contracts.Responses;
using Haversack.Api.IntegrationTests.Infrastructure;
using Haversack.Application.Core.Common.Collections;
using Haversack.Application.Core.Common.Concurrency;
using Haversack.Application.Core.Common.Results;
using Haversack.Application.Features.Library.Model.Dtos;
using Haversack.Application.Features.Library.Ports.DocumentQueries;
using Haversack.Application.Features.Library.Ports.SpaceDocumentLock;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;
using Xunit;

namespace Haversack.Api.IntegrationTests.Features.Library;

public sealed class DocumentLimitTests(ApiFixture fixture) : IntegrationTestBase(fixture)
{
    private const string _spacesRoute = "/api/v1/spaces";

    private static readonly TimeSpan _cap = TimeSpan.FromSeconds(30);

    private static readonly TimeSpan _countHold = TimeSpan.FromSeconds(2);

    // Well under the lock's wait limit: a creation that waited on another space's lock would run out of it.
    private static readonly TimeSpan _withoutWaiting = TimeSpan.FromSeconds(5);

    [Fact]
    public async Task TheTwoThousandthDocument_IsCreated_AndTheNextAnswers409LimitReached_AndIsNotWritten()
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceAsync(client);
        await InsertDocumentsAsync(spaceId, 1999);

        using var last = await PostDocumentAsync(client, spaceId);
        using var refused = await PostDocumentAsync(client, spaceId);

        last.StatusCode.ShouldBe(HttpStatusCode.Created);
        refused.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var problem = await ApiJson.ReadProblemAsync(refused, TestToken);
        problem.Code.ShouldBe("document.limitReached");
        problem.Detail.ShouldNotBeNull().ShouldContain("2000");
        (await CountDocumentsOfAsync(spaceId)).ShouldBe(2000);
    }

    [Fact]
    public async Task TheDocumentsOfAnotherSpace_DoNotCount()
    {
        var (client, _, _) = await SignInAsync();
        var full = await CreateSpaceAsync(client);
        var other = await CreateSpaceAsync(client);
        await InsertDocumentsAsync(full, 2000);

        using var response = await PostDocumentAsync(client, other);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    [Fact]
    public async Task TwoCreationsAtOnce_AtTheLastPlace_GiveOne201AndOne409LimitReached()
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceAsync(client);
        await InsertDocumentsAsync(spaceId, 1999);
        var bothCounted = new Rendezvous(2);
        await using var host = HostWith(services => HoldEveryCount(services, async cancellationToken =>
        {
            try
            {
                await bothCounted.ArriveAsync(cancellationToken).WaitAsync(_countHold, cancellationToken);
            }
            catch (TimeoutException)
            {
                // Expected under the lock, where the second count cannot start before the first creation commits.
            }
        }));
        using var caller = AsSameCaller(host, client);

        var responses = await Task.WhenAll(PostDocumentAsync(caller, spaceId), PostDocumentAsync(caller, spaceId));

        responses.Select(response => response.StatusCode)
            .ShouldBe([HttpStatusCode.Created, HttpStatusCode.Conflict], ignoreOrder: true);
        var refused = responses.Single(response => response.StatusCode == HttpStatusCode.Conflict);
        (await ApiJson.ReadProblemAsync(refused, TestToken)).Code.ShouldBe("document.limitReached");
        (await CountDocumentsOfAsync(spaceId)).ShouldBe(2000);

        foreach (var response in responses)
        {
            response.Dispose();
        }
    }

    [Fact]
    public async Task WhileTheSpacesLockIsHeldPastTheWaitLimit_TheCreationAnswers409LimitBusy_AndTheSameKeyCreatesAfterwards()
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceAsync(client);
        string key = Guid.NewGuid().ToString();

        await WhileTheLockIsHeldAsync(spaceId, async () =>
        {
            using var response = await PostDocumentAsync(client, spaceId, key).WaitAsync(_cap, TestToken);

            response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
            (await ApiJson.ReadProblemAsync(response, TestToken)).Code.ShouldBe("document.limitBusy");
            (await CountDocumentsOfAsync(spaceId)).ShouldBe(0);
        });
        using var retried = await PostDocumentAsync(client, spaceId, key);

        retried.StatusCode.ShouldBe(HttpStatusCode.Created);
        (await CountDocumentsOfAsync(spaceId)).ShouldBe(1);
    }

    [Fact]
    public async Task WhileTheLockOfASpaceIsHeld_AnotherSpaceDoesNotWait()
    {
        var (client, _, _) = await SignInAsync();
        var held = await CreateSpaceAsync(client);
        var other = await CreateSpaceAsync(client);

        await WhileTheLockIsHeldAsync(held, async () =>
        {
            using var response = await PostDocumentAsync(client, other).WaitAsync(_withoutWaiting, TestToken);

            response.StatusCode.ShouldBe(HttpStatusCode.Created);
        });
    }

    [Fact]
    public async Task ACreationRefusedUnderAKey_GoesThroughUnderThatKey_OnceAPlaceIsFreed()
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceAsync(client);
        await InsertDocumentsAsync(spaceId, 2000);
        string key = Guid.NewGuid().ToString();

        using var refused = await PostDocumentAsync(client, spaceId, key);
        await DeleteOneDocumentAsync(spaceId);
        using var retried = await PostDocumentAsync(client, spaceId, key);

        refused.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        retried.StatusCode.ShouldBe(HttpStatusCode.Created);
        (await CountDocumentsOfAsync(spaceId)).ShouldBe(2000);
    }

    private static async Task<Guid> CreateSpaceAsync(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync(
            _spacesRoute,
            new CreateSpaceRequest("Alpha", null, null, "CAMPAIGN"),
            TestToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        return (await ApiJson.ReadAsync<SpaceResponse>(response, TestToken)).Id;
    }

    private static async Task<HttpResponseMessage> PostDocumentAsync(
        HttpClient client,
        Guid spaceId,
        string? idempotencyKey = null)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            new Uri($"{_spacesRoute}/{spaceId}/documents", UriKind.Relative))
        {
            Content = JsonContent.Create(new CreateDocumentRequest("Alpha", null)),
        };

        if (idempotencyKey is not null)
        {
            request.Headers.Add("Idempotency-Key", idempotencyKey);
        }

        return await client.SendAsync(request, TestToken);
    }

    private async Task WhileTheLockIsHeldAsync(Guid spaceId, Func<Task> assert)
    {
        await using var scope = Fixture.Factory.Services.CreateAsyncScope();
        var taken = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var holder = scope.ServiceProvider.GetRequiredService<ISpaceDocumentLock>().RunExclusivelyAsync(
            spaceId,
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
            await assert();
        }
        finally
        {
            release.SetResult();
            await holder;
        }
    }

    private Task InsertDocumentsAsync(Guid spaceId, int count) =>
        Database.ExecuteAsync(
            $"""
            INSERT INTO library."Documents" ("Id", "SpaceId", "FolderId", "Title", "Visibility", "CreatedAt")
            SELECT gen_random_uuid(), "SpaceId", "Id", 'Alpha', 'GM_ONLY', now()
            FROM library."Folders", generate_series(1, {count})
            WHERE "SpaceId" = '{spaceId}' AND "Name" = 'Non classés'
            """,
            TestToken);

    private Task DeleteOneDocumentAsync(Guid spaceId) =>
        Database.ExecuteAsync(
            $"""
            DELETE FROM library."Documents"
            WHERE "Id" = (SELECT "Id" FROM library."Documents" WHERE "SpaceId" = '{spaceId}' LIMIT 1)
            """,
            TestToken);

    private Task<int> CountDocumentsOfAsync(Guid spaceId) =>
        Database.CountAsync($"""SELECT COUNT(*) FROM library."Documents" WHERE "SpaceId" = '{spaceId}'""", TestToken);

    private WebApplicationFactory<Program> HostWith(Action<IServiceCollection> configure) =>
        Fixture.Factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(configure));

    private static HttpClient AsSameCaller(WebApplicationFactory<Program> host, HttpClient signedIn)
    {
        var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = signedIn.DefaultRequestHeaders.Authorization;

        return client;
    }

    private static void HoldEveryCount(IServiceCollection services, Func<CancellationToken, Task> hold)
    {
        var queries = services.Single(descriptor => descriptor.ServiceType == typeof(IDocumentQueries)).ImplementationType!;

        services.Replace(ServiceDescriptor.Scoped<IDocumentQueries>(provider => new HeldDocumentQueries(
            (IDocumentQueries)ActivatorUtilities.CreateInstance(provider, queries),
            hold)));
    }

    private sealed class HeldDocumentQueries(IDocumentQueries queries, Func<CancellationToken, Task> hold)
        : IDocumentQueries
    {
        public async Task<int> CountForSpaceAsync(Guid spaceId, CancellationToken cancellationToken = default)
        {
            int documents = await queries.CountForSpaceAsync(spaceId, cancellationToken);
            await hold(cancellationToken);

            return documents;
        }

        public Task<Versioned<DocumentDto>?> GetAsync(
            Guid spaceId,
            Guid documentId,
            CancellationToken cancellationToken = default) =>
            queries.GetAsync(spaceId, documentId, cancellationToken);

        public Task<PagedResult<DocumentSummaryDto>> GetPageForFolderAsync(
            Guid spaceId,
            Guid folderId,
            FeaturePageRequest<DocumentFilter> request,
            CancellationToken cancellationToken = default) =>
            queries.GetPageForFolderAsync(spaceId, folderId, request, cancellationToken);
    }
}
