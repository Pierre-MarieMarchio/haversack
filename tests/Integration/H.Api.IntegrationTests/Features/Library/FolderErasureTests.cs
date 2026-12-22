using System.Net;
using System.Net.Http.Json;
using Haversack.Api.Features.Spaces.Contracts.Requests;
using Haversack.Api.Features.Spaces.Contracts.Responses;
using Haversack.Api.IntegrationTests.Infrastructure;
using Haversack.Application.Core.Common.Ports;
using Haversack.Domain.Core.Common.Primitives;
using Haversack.Domain.Features.Spaces.Model.Entities;
using Haversack.Domain.Features.Spaces.Model.ValueObjects;
using Haversack.Domain.Features.Spaces.Repositories;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace Haversack.Api.IntegrationTests.Features.Library;

public sealed class FolderErasureTests(ApiFixture fixture) : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task DeletingAnAccount_ErasesTheFoldersOfItsSpaces_AndThoseOfAnotherAccountStay()
    {
        var leaver = await SignInAsync("leaver");
        var stayer = await SignInAsync("stayer");
        var left = await CreateSpaceAsync(leaver.Client);
        var kept = await CreateSpaceAsync(stayer.Client);
        (await CountFoldersOfAsync(left)).ShouldBe(5);

        await DeleteAccountAsync(leaver);

        (await CountFoldersOfAsync(left)).ShouldBe(0);
        (await CountFoldersOfAsync(kept)).ShouldBe(5);
    }

    [Fact]
    public async Task ASpaceWhoseAccountIsGone_LosesItsFoldersToTheSweep()
    {
        var spaceId = await AddSpaceAsync(ownerId: Guid.CreateVersion7());
        (await CountFoldersOfAsync(spaceId)).ShouldBe(5);

        await SweepOrphanedUserDataAsync();

        (await CountFoldersOfAsync(spaceId)).ShouldBe(0);
    }

    [Fact]
    public async Task FoldersThatCannotBeErased_StayWithTheirSpace_UntilASweepErasesBoth()
    {
        var leaver = await SignInAsync("leaver");
        var spaceId = await CreateSpaceAsync(leaver.Client);
        await Database.ExecuteAsync(
            """
            CREATE FUNCTION library."RefuseErasure"() RETURNS trigger LANGUAGE plpgsql
            AS $$ BEGIN RAISE EXCEPTION 'refused by the test'; END $$;
            CREATE TRIGGER "TR_Test_RefusedErasure" BEFORE DELETE ON library."Folders"
            FOR EACH ROW EXECUTE FUNCTION library."RefuseErasure"();
            """,
            TestToken);

        try
        {
            await DeleteAccountAsync(leaver);
        }
        finally
        {
            await Database.ExecuteAsync("""DROP FUNCTION library."RefuseErasure" CASCADE""", CancellationToken.None);
        }

        (await CountSpacesAsync(spaceId)).ShouldBe(1);
        (await CountFoldersOfAsync(spaceId)).ShouldBe(5);

        await SweepOrphanedUserDataAsync();

        (await CountSpacesAsync(spaceId)).ShouldBe(0);
        (await CountFoldersOfAsync(spaceId)).ShouldBe(0);
    }

    private static async Task<Guid> CreateSpaceAsync(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync(
            "/api/v1/spaces",
            new CreateSpaceRequest("Alpha", null, null, "CAMPAIGN"),
            TestToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        return (await ApiJson.ReadAsync<SpaceResponse>(response, TestToken)).Id;
    }

    private async Task<Guid> AddSpaceAsync(Guid ownerId)
    {
        await using var scope = Fixture.Factory.Services.CreateAsyncScope();
        var space = Space.Create(
            UserId.Create(ownerId),
            SpaceType.Campaign,
            new SpaceContent("Alpha", null, null),
            Clock.GetUtcNow());

        scope.ServiceProvider.GetRequiredService<ISpaceRepository>().Add(space);
        await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(TestToken);

        return space.Id;
    }

    private Task<int> CountSpacesAsync(Guid spaceId) =>
        Database.CountAsync($"""SELECT COUNT(*) FROM spaces."Spaces" WHERE "Id" = '{spaceId}'""", TestToken);

    private Task<int> CountFoldersOfAsync(Guid spaceId) =>
        Database.CountAsync($"""SELECT COUNT(*) FROM library."Folders" WHERE "SpaceId" = '{spaceId}'""", TestToken);
}
