using System.Net;
using System.Net.Http.Json;
using Haversack.Api.Features.Spaces.Contracts.Requests;
using Haversack.Api.IntegrationTests.Infrastructure;
using Haversack.Application.Core.Common.Ports;
using Haversack.Domain.Core.Common.Primitives;
using Haversack.Domain.Features.Spaces.Model.Entities;
using Haversack.Domain.Features.Spaces.Model.ValueObjects;
using Haversack.Domain.Features.Spaces.Repositories;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace Haversack.Api.IntegrationTests.Features.Spaces;

public sealed class SpaceErasureTests(ApiFixture fixture) : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task DeletingAnAccount_LeavesNeitherItsSpacesNorTheirReplayableResponses()
    {
        var leaver = await SignInAsync("leaver");
        var stayer = await SignInAsync("stayer");
        await CreateSpaceAsync(leaver.Client, "leavers-space");
        await CreateSpaceAsync(stayer.Client, "stayers-space");
        (await CountSpacesOfAsync(leaver.Session.UserId)).ShouldBe(1);
        (await CountResponsesOfAsync(leaver.Session.UserId)).ShouldBe(1);

        await DeleteAccountAsync(leaver);

        (await CountSpacesOfAsync(leaver.Session.UserId)).ShouldBe(0);
        (await CountResponsesOfAsync(leaver.Session.UserId)).ShouldBe(0);
        (await CountSpacesOfAsync(stayer.Session.UserId)).ShouldBe(1);
        (await CountResponsesOfAsync(stayer.Session.UserId)).ShouldBe(1);
    }

    [Fact]
    public async Task ASpaceWhoseAccountIsGone_IsErasedByTheSweep()
    {
        var (client, _, session) = await SignInAsync();
        await CreateSpaceAsync(client, "living-space");
        var gone = Guid.CreateVersion7();
        await AddSpaceAsync(gone);
        (await CountSpacesOfAsync(gone)).ShouldBe(1);

        await SweepOrphanedUserDataAsync();

        (await CountSpacesOfAsync(gone)).ShouldBe(0);
        (await CountSpacesOfAsync(session.UserId)).ShouldBe(1);
    }

    private static async Task CreateSpaceAsync(HttpClient client, string key)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/spaces")
        {
            Content = JsonContent.Create(new CreateSpaceRequest("Alpha", null, null, "CAMPAIGN")),
        };
        request.Headers.Add("Idempotency-Key", key);

        using var response = await client.SendAsync(request, TestToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    private async Task AddSpaceAsync(Guid ownerId)
    {
        await using var scope = Fixture.Factory.Services.CreateAsyncScope();

        scope.ServiceProvider.GetRequiredService<ISpaceRepository>().Add(Space.Create(
            UserId.Create(ownerId),
            SpaceType.Campaign,
            new SpaceContent("Alpha", null, null),
            Clock.GetUtcNow()));
        await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(TestToken);
    }

    private Task<int> CountSpacesOfAsync(Guid ownerId) =>
        Database.CountAsync($"""SELECT COUNT(*) FROM spaces."Spaces" WHERE "OwnerId" = '{ownerId}'""", TestToken);

    private Task<int> CountResponsesOfAsync(Guid userId) =>
        Database.CountAsync($"""SELECT COUNT(*) FROM platform."IdempotencyKeys" WHERE "UserId" = '{userId}'""", TestToken);
}
