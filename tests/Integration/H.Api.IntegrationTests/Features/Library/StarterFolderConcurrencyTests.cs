using System.Net;
using System.Net.Http.Json;
using Haversack.Api.Features.Library.Contracts.Requests;
using Haversack.Api.Features.Spaces.Contracts.Requests;
using Haversack.Api.Features.Spaces.Contracts.Responses;
using Haversack.Api.IntegrationTests.Infrastructure;
using Haversack.Application.Features.Library.Model.Dtos;
using Haversack.Application.Features.Library.Ports.FolderQueries;
using Haversack.Application.Features.Library.Services;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;
using Xunit;

namespace Haversack.Api.IntegrationTests.Features.Library;

public sealed class StarterFolderConcurrencyTests(ApiFixture fixture) : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task TwoRunsAtOnce_ForOneSpace_LeaveOneSetOfFolders_AndNeitherFails()
    {
        var spaceId = Guid.CreateVersion7();
        var bothHaveRead = new Rendezvous(2);
        await using var host = Fixture.Factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(
            services => HoldEveryReadUntil(services, bothHaveRead)));

        await Task.WhenAll(GiveFoldersAsync(host.Services, spaceId), GiveFoldersAsync(host.Services, spaceId));

        (await Database.CountAsync(
                $"""SELECT COUNT(*) FROM library."Folders" WHERE "SpaceId" = '{spaceId}'""",
                TestToken))
            .ShouldBe(5);
    }

    [Fact]
    public async Task TwoFirstDocumentsAtOnce_InASpaceLeftWithoutFolders_AreBothCreated()
    {
        var (client, _, _) = await SignInAsync();
        using var space = await client.PostAsJsonAsync(
            "/api/v1/spaces",
            new CreateSpaceRequest("Alpha", null, null, "CAMPAIGN"),
            TestToken);
        var spaceId = (await ApiJson.ReadAsync<SpaceResponse>(space, TestToken)).Id;
        await Database.ExecuteAsync($"""DELETE FROM library."Folders" WHERE "SpaceId" = '{spaceId}'""", TestToken);
        var bothHaveRead = new Rendezvous(2);
        await using var host = Fixture.Factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(
            services => HoldEveryReadUntil(services, bothHaveRead)));
        using var held = host.CreateClient();
        held.DefaultRequestHeaders.Authorization = client.DefaultRequestHeaders.Authorization;
        string documents = $"/api/v1/spaces/{spaceId}/documents";

        var responses = await Task.WhenAll(
            held.PostAsJsonAsync(documents, new CreateDocumentRequest("Alpha", null), TestToken),
            held.PostAsJsonAsync(documents, new CreateDocumentRequest("Beta", null), TestToken));

        responses.Select(response => response.StatusCode).ShouldAllBe(status => status == HttpStatusCode.Created);

        foreach (var response in responses)
        {
            response.Dispose();
        }
    }

    private static void HoldEveryReadUntil(IServiceCollection services, Rendezvous rendezvous)
    {
        var queries = services.Single(descriptor => descriptor.ServiceType == typeof(IFolderQueries)).ImplementationType!;

        services.Replace(ServiceDescriptor.Scoped<IFolderQueries>(provider => new HeldFolderQueries(
            (IFolderQueries)ActivatorUtilities.CreateInstance(provider, queries),
            rendezvous)));
    }

    private static async Task GiveFoldersAsync(IServiceProvider host, Guid spaceId)
    {
        await using var scope = host.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<IStarterFolderService>().CreateForSpaceAsync(spaceId, TestToken);
    }

    private sealed class HeldFolderQueries(IFolderQueries queries, Rendezvous rendezvous) : IFolderQueries
    {
        public async Task<IReadOnlyList<FolderDto>> GetForSpaceAsync(
            Guid spaceId,
            CancellationToken cancellationToken = default)
        {
            var folders = await queries.GetForSpaceAsync(spaceId, cancellationToken);
            await rendezvous.ArriveAsync(cancellationToken);

            return folders;
        }

        public Task<bool> ExistsAsync(
            Guid spaceId,
            Guid folderId,
            CancellationToken cancellationToken = default) =>
            queries.ExistsAsync(spaceId, folderId, cancellationToken);

        public Task<Guid?> FindUnsortedAsync(
            Guid spaceId,
            CancellationToken cancellationToken = default) =>
            queries.FindUnsortedAsync(spaceId, cancellationToken);

        public Task<IReadOnlyList<Guid>> FindSpacesWithoutUnsortedAsync(
            IReadOnlyList<Guid> spaceIds,
            CancellationToken cancellationToken = default) =>
            queries.FindSpacesWithoutUnsortedAsync(spaceIds, cancellationToken);

        public Task<IReadOnlyList<Guid>> ListSpaceIdsAsync(
            Guid? after,
            int limit,
            CancellationToken cancellationToken = default) =>
            queries.ListSpaceIdsAsync(after, limit, cancellationToken);
    }
}
