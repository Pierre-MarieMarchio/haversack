using System.Net;
using System.Net.Http.Json;
using Haversack.Api.Features.Library.Contracts.Requests;
using Haversack.Api.Features.Library.Contracts.Responses;
using Haversack.Api.Features.Spaces.Contracts.Requests;
using Haversack.Api.Features.Spaces.Contracts.Responses;
using Haversack.Api.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace Haversack.Api.IntegrationTests.Features.Library;

public sealed class FolderFieldTests(ApiFixture fixture) : IntegrationTestBase(fixture), IDeclaresForeignRecords
{
    private const string _spacesRoute = "/api/v1/spaces";

    private const string _foldersRoute = "api/v{version:apiVersion}/spaces/{spaceId:guid}/folders";

    private static readonly (string Name, bool IsUnsorted)[] _starterFolders =
    [
        ("Personnages", false),
        ("Joueurs", false),
        ("Scénarios", false),
        ("Notes", false),
        ("Non classés", true),
    ];

    public static IEnumerable<ForeignRecord> ForeignRecords =>
    [
        new($"GET {_foldersRoute}", GiveTheOwnerASpaceAsync, AreStillThereAsync),
    ];

    [Theory]
    [InlineData("CAMPAIGN")]
    [InlineData("ONE_SHOT")]
    public async Task ACreatedSpace_ShowsItsStarterFolders_AsSoonAsItIsAnswered(string type)
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceAsync(client, type, TestToken);

        var folders = await ReadFoldersAsync(client, spaceId, TestToken);

        folders.Select(folder => (folder.Name, folder.IsUnsorted)).ShouldBe(_starterFolders);
    }

    [Fact]
    public async Task TheFolders_AreReadInTheOrderKeptForThem_TheUnsortedOneLast()
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceAsync(client, "CAMPAIGN", TestToken);
        await Database.ExecuteAsync(
            $"""UPDATE library."Folders" SET "Order" = -"Order" WHERE "SpaceId" = '{spaceId}'""",
            TestToken);

        var folders = await ReadFoldersAsync(client, spaceId, TestToken);

        folders.Select(folder => folder.Name)
            .ShouldBe(["Notes", "Scénarios", "Joueurs", "Personnages", "Non classés"]);
    }

    [Fact]
    public async Task TheFoldersRead_AreThoseOfTheSpaceAskedFor_AndNoOther()
    {
        var owner = await SignInAsync("owner");
        var other = await SignInAsync("other");
        var spaceId = await CreateSpaceAsync(owner.Client, "CAMPAIGN", TestToken);
        await CreateSpaceAsync(other.Client, "CAMPAIGN", TestToken);

        var folders = await ReadFoldersAsync(owner.Client, spaceId, TestToken);

        var rows = await Database.QueryAsync(
            $"""SELECT "Id" FROM library."Folders" WHERE "SpaceId" = '{spaceId}'""",
            TestToken);
        rows.Count.ShouldBe(_starterFolders.Length);
        folders.Select(folder => folder.Id.ToString()).ShouldBe(rows, ignoreOrder: true);
    }

    [Fact]
    public async Task EachFolder_SaysHowManyDocumentsOfItsSpaceItHolds()
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceAsync(client, "CAMPAIGN", TestToken);
        var otherSpaceId = await CreateSpaceAsync(client, "CAMPAIGN", TestToken);
        var folders = await ReadFoldersAsync(client, spaceId, TestToken);
        await CreateDocumentAsync(client, spaceId, folders[0].Id);
        await CreateDocumentAsync(client, spaceId, folders[0].Id);
        await CreateDocumentAsync(client, spaceId, folders[3].Id);
        var strayed = await CreateDocumentAsync(client, otherSpaceId, folderId: null);
        // No route writes such a row: it is what shows that the space is asked for along with the folder.
        await Database.ExecuteAsync(
            $"""UPDATE library."Documents" SET "FolderId" = '{folders[1].Id}' WHERE "Id" = '{strayed}'""",
            TestToken);

        var counted = await ReadFoldersAsync(client, spaceId, TestToken);

        counted.Select(folder => (folder.Name, folder.DocumentCount))
            .ShouldBe([("Personnages", 2), ("Joueurs", 0), ("Scénarios", 0), ("Notes", 1), ("Non classés", 0)]);
    }

    [Fact]
    public async Task ACallerWithoutAnAccount_Answers401()
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceAsync(client, "CAMPAIGN", TestToken);

        using var response = await CreateClient().GetAsync(FoldersOf(spaceId), TestToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task AnotherAccount_IsRefusedTheFolders_WithTheCodeOfTheSpace()
    {
        var owner = await SignInAsync("owner");
        var intruder = await SignInAsync("intruder");
        var spaceId = await CreateSpaceAsync(owner.Client, "CAMPAIGN", TestToken);

        using var space = await intruder.Client.GetAsync(new Uri($"{_spacesRoute}/{spaceId}", UriKind.Relative), TestToken);
        using var folders = await intruder.Client.GetAsync(FoldersOf(spaceId), TestToken);

        space.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        folders.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await ApiJson.ReadProblemAsync(space, TestToken)).Code.ShouldBe("space.notFound");
        (await ApiJson.ReadProblemAsync(folders, TestToken)).Code.ShouldBe("space.notFound");
    }

    private static Uri FoldersOf(Guid spaceId) => new($"{_spacesRoute}/{spaceId}/folders", UriKind.Relative);

    private static async Task<Guid> CreateSpaceAsync(HttpClient client, string type, CancellationToken cancellationToken)
    {
        using var response = await client.PostAsJsonAsync(
            _spacesRoute,
            new CreateSpaceRequest("Alpha", null, null, type),
            cancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        return (await ApiJson.ReadAsync<SpaceResponse>(response, cancellationToken)).Id;
    }

    private static async Task<Guid> CreateDocumentAsync(HttpClient client, Guid spaceId, Guid? folderId)
    {
        using var response = await client.PostAsJsonAsync(
            new Uri($"{_spacesRoute}/{spaceId}/documents", UriKind.Relative),
            new CreateDocumentRequest("Alpha", folderId),
            TestToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        return (await ApiJson.ReadAsync<DocumentResponse>(response, TestToken)).Id;
    }

    private static async Task<IReadOnlyList<FolderResponse>> ReadFoldersAsync(
        HttpClient client,
        Guid spaceId,
        CancellationToken cancellationToken)
    {
        using var response = await client.GetAsync(FoldersOf(spaceId), cancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        return (await ApiJson.ReadAsync<FoldersResponse>(response, cancellationToken)).Folders;
    }

    private static async Task<string> GiveTheOwnerASpaceAsync(ForeignRecordScene scene) =>
        (await CreateSpaceAsync(scene.Owner.Client, "CAMPAIGN", scene.CancellationToken)).ToString();

    private static async Task<bool> AreStillThereAsync(ForeignRecordScene scene, string spaceId) =>
        (await ReadFoldersAsync(scene.Owner.Client, Guid.Parse(spaceId), scene.CancellationToken)).Count
            == _starterFolders.Length;
}
