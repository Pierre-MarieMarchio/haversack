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
