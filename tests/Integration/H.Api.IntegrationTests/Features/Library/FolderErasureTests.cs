using System.Net;
using System.Net.Http.Json;
using Haversack.Api.Features.Library.Contracts.Requests;
using Haversack.Api.Features.Spaces.Contracts.Requests;
using Haversack.Api.Features.Spaces.Contracts.Responses;
using Haversack.Api.IntegrationTests.Infrastructure;
using Haversack.Application.Core.Common.Ports;
using Haversack.Application.Features.Library.Services;
using Haversack.Application.Features.Library.UseCases.Commands.EraseContentOfVanishedSpaces;
using Haversack.Domain.Core.Common.Primitives;
using Haversack.Domain.Features.Spaces.Model.Entities;
using Haversack.Domain.Features.Spaces.Model.ValueObjects;
using Haversack.Domain.Features.Spaces.Repositories;
using Mediator;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace Haversack.Api.IntegrationTests.Features.Library;

public sealed class FolderErasureTests(ApiFixture fixture) : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task DeletingAnAccount_ErasesTheFoldersAndDocumentsOfItsSpaces_AndThoseOfAnotherAccountStay()
    {
        var leaver = await SignInAsync("leaver");
        var stayer = await SignInAsync("stayer");
        Guid[] left = [await CreateSpaceAsync(leaver.Client), await CreateSpaceAsync(leaver.Client)];
        var kept = await CreateSpaceAsync(stayer.Client);
        await CreateDocumentAsync(leaver.Client, left[0]);
        await CreateDocumentAsync(leaver.Client, left[1]);
        await CreateDocumentAsync(stayer.Client, kept);

        foreach (var spaceId in left)
        {
            (await CountFoldersOfAsync(spaceId)).ShouldBe(5);
            (await CountDocumentsOfAsync(spaceId)).ShouldBe(1);
        }

        await DeleteAccountAsync(leaver);

        foreach (var spaceId in left)
        {
            (await CountFoldersOfAsync(spaceId)).ShouldBe(0);
            (await CountDocumentsOfAsync(spaceId)).ShouldBe(0);
        }

        (await CountFoldersOfAsync(kept)).ShouldBe(5);
        (await CountDocumentsOfAsync(kept)).ShouldBe(1);
    }

    [Fact]
    public async Task TheDocumentsOfAVanishedSpace_AreErasedByThePass_WithItsFolders()
    {
        var (client, _, _) = await SignInAsync();
        var vanished = await CreateSpaceAsync(client);
        var living = await CreateSpaceAsync(client);
        await CreateDocumentAsync(client, vanished);
        await CreateDocumentAsync(client, living);
        await Database.ExecuteAsync($"""DELETE FROM spaces."Spaces" WHERE "Id" = '{vanished}'""", TestToken);
        (await CountDocumentsOfAsync(vanished)).ShouldBe(1);

        await EraseContentOfVanishedSpacesAsync();

        (await CountDocumentsOfAsync(vanished)).ShouldBe(0);
        (await CountFoldersOfAsync(vanished)).ShouldBe(0);
        (await CountDocumentsOfAsync(living)).ShouldBe(1);
        (await CountFoldersOfAsync(living)).ShouldBe(5);
    }

    [Fact]
    public async Task ErasingTheContentOfASpace_DeletesItsBlocksWithItsDocuments_WithoutReadingThem()
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceAsync(client);
        await CreateDocumentAsync(client, spaceId);
        await InsertABlockPerDocumentOfAsync(spaceId);
        var commands = new RecordedCommands();
        await using var host = commands.HostOver(Fixture.Factory);
        await using var scope = host.Services.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<ILibraryErasureService>().EraseAsync([spaceId], TestToken);

        (await CountDocumentsOfAsync(spaceId)).ShouldBe(0);
        (await CountBlocksAsync()).ShouldBe(0);
        commands.Texts.ShouldContain(text => text.Contains("DELETE FROM library.\"Documents\"", StringComparison.Ordinal));
        commands.Texts.ShouldNotContain(text => text.Contains("DocumentBlocks", StringComparison.Ordinal));
    }

    [Fact]
    public async Task PreparingTheErasure_DeletesNothing_UntilTheCallerSaves()
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceAsync(client);
        await CreateDocumentAsync(client, spaceId);
        await InsertABlockPerDocumentOfAsync(spaceId);
        await using var scope = Fixture.Factory.Services.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<ISpaceContentErasure>().PrepareAsync([spaceId], TestToken);

        (await CountDocumentsOfAsync(spaceId)).ShouldBe(1);
        (await CountBlocksAsync()).ShouldBe(1);
        await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(TestToken);
        (await CountDocumentsOfAsync(spaceId)).ShouldBe(0);
        (await CountBlocksAsync()).ShouldBe(0);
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
    public async Task FoldersThatCannotBeErased_StayWithTheirSpaceAndItsDocuments_UntilASweepErasesAll()
    {
        var leaver = await SignInAsync("leaver");
        var spaceId = await CreateSpaceAsync(leaver.Client);
        await CreateDocumentAsync(leaver.Client, spaceId);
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
        (await CountDocumentsOfAsync(spaceId)).ShouldBe(1);

        await SweepOrphanedUserDataAsync();

        (await CountSpacesAsync(spaceId)).ShouldBe(0);
        (await CountFoldersOfAsync(spaceId)).ShouldBe(0);
        (await CountDocumentsOfAsync(spaceId)).ShouldBe(0);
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

    private static async Task CreateDocumentAsync(HttpClient client, Guid spaceId)
    {
        using var response = await client.PostAsJsonAsync(
            $"/api/v1/spaces/{spaceId}/documents",
            new CreateDocumentRequest("Alpha", null),
            TestToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    private async Task EraseContentOfVanishedSpacesAsync()
    {
        await using var scope = Fixture.Factory.Services.CreateAsyncScope();

        var run = await scope.ServiceProvider.GetRequiredService<ISender>()
            .Send(new EraseContentOfVanishedSpacesCommand(), TestToken);

        run.IsSuccess.ShouldBeTrue();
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

    private Task InsertABlockPerDocumentOfAsync(Guid spaceId) =>
        Database.ExecuteAsync(
            $"""
            INSERT INTO library."DocumentBlocks" ("DocumentId", "Order", "Type", "Content")
            SELECT "Id", 0, 'TEXT', '[]' FROM library."Documents" WHERE "SpaceId" = '{spaceId}'
            """,
            TestToken);

    private Task<int> CountBlocksAsync() =>
        Database.CountAsync("""SELECT COUNT(*) FROM library."DocumentBlocks" """, TestToken);

    private Task<int> CountDocumentsOfAsync(Guid spaceId) =>
        Database.CountAsync($"""SELECT COUNT(*) FROM library."Documents" WHERE "SpaceId" = '{spaceId}'""", TestToken);
}
