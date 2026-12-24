using System.Data.Common;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Haversack.Api.Features.Library.Contracts.Requests;
using Haversack.Api.Features.Library.Contracts.Responses;
using Haversack.Api.Features.Spaces.Contracts.Requests;
using Haversack.Api.Features.Spaces.Contracts.Responses;
using Haversack.Api.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace Haversack.Api.IntegrationTests.Features.Library;

public sealed class DocumentFieldTests(ApiFixture fixture) : IntegrationTestBase(fixture), IDeclaresForeignRecords
{
    private const string _spacesRoute = "/api/v1/spaces";

    private const string _documentsRoute = "api/v{version:apiVersion}/spaces/{spaceId:guid}/documents";

    private const string _oneRoute = _documentsRoute + "/{documentId:guid}";

    public static IEnumerable<ForeignRecord> ForeignRecords =>
    [
        new($"POST {_documentsRoute}", GiveTheOwnerASpaceAsync, HoldsNoDocumentAsync)
        {
            Body = _ => JsonContent.Create(new CreateDocumentRequest("Alpha", null)),
        },
        new($"GET {_oneRoute}", GiveTheOwnerADocumentAsync, IsStillThereAsync) { AbsentId = AnAbsentDocument },
        new($"HEAD {_oneRoute}", GiveTheOwnerADocumentAsync, IsStillThereAsync) { AbsentId = AnAbsentDocument },
        new($"PATCH {_oneRoute}", GiveTheOwnerADocumentAsync, KeepsItsTitleAsync)
        {
            AbsentId = AnAbsentDocument,
            Body = _ => JsonContent.Create(new RenameDocumentRequest { Title = "Beta" }),
        },
        new($"PUT {_oneRoute}/content", GiveTheOwnerADocumentAsync, IsStillEmptyAsync)
        {
            AbsentId = AnAbsentDocument,
            Body = _ => JsonContent.Create(AContent()),
        },
    ];

    [Fact]
    public async Task ACreatedDocument_IsReadAtItsLocation_AsItWasAnswered()
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceAsync(client, TestToken);
        var folderId = await FolderNamedAsync(client, spaceId, "Personnages");

        using var response = await PostAsync(client, spaceId, new CreateDocumentRequest("Alpha", folderId));

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        response.Headers.ETag.ShouldNotBeNull();
        var created = await ApiJson.ReadAsync<DocumentResponse>(response, TestToken);
        created.Title.ShouldBe("Alpha");
        created.FolderId.ShouldBe(folderId);
        response.Headers.Location!.ToString().ShouldEndWith($"{_spacesRoute}/{spaceId}/documents/{created.Id}");

        using var read = await client.GetAsync(response.Headers.Location, TestToken);

        read.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ApiJson.ReadAsync<DocumentResponse>(read, TestToken)).ShouldBeEquivalentTo(created);
        read.Headers.ETag.ShouldBe(response.Headers.ETag);
    }

    [Fact]
    public async Task ADocumentChangedSinceItsCreation_IsReadWithBothItsDates()
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceAsync(client, TestToken);
        var created = await CreateDocumentAsync(client, spaceId, TestToken);
        var createdAt = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
        var lastModifiedAt = createdAt.AddMinutes(30);
        await Database.ExecuteAsync(
            $"""
            UPDATE library."Documents"
            SET "CreatedAt" = {DatabaseServer.Literal(createdAt)}, "LastModifiedAt" = {DatabaseServer.Literal(lastModifiedAt)}
            WHERE "Id" = {DatabaseServer.Literal(created.Id)}
            """,
            TestToken);

        using var response = await client.GetAsync(DocumentOf(spaceId, created.Id), TestToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var read = await ApiJson.ReadAsync<DocumentResponse>(response, TestToken);
        read.CreatedAt.ShouldBe(createdAt);
        read.LastModifiedAt.ShouldBe(lastModifiedAt);
    }

    [Fact]
    public async Task TwoDocumentsOfASpace_MayShareOneTitle()
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceAsync(client, TestToken);

        var first = await CreateDocumentAsync(client, spaceId, TestToken);
        var second = await CreateDocumentAsync(client, spaceId, TestToken);

        second.Title.ShouldBe(first.Title);
        second.Id.ShouldNotBe(first.Id);
        (await CountDocumentsOfAsync(spaceId)).ShouldBe(2);
    }

    public static TheoryData<string?> RefusedTitles => new()
    {
        string.Empty,
        "   ",
        new string('a', 501),
        (string?)null,
    };

    [Theory]
    [MemberData(nameof(RefusedTitles))]
    public async Task ARefusedTitle_Answers400_NamingTheTitle_AndWritesNothing(string? title)
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceAsync(client, TestToken);

        using var response = await PostAsync(client, spaceId, new CreateDocumentRequest(title!, null));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await ApiJson.ReadProblemAsync(response, TestToken);
        problem.Code.ShouldBe("request.validationFailed");
        problem.Body.ShouldContain("\"title\"");
        (await CountDocumentsOfAsync(spaceId)).ShouldBe(0);
    }

    [Fact]
    public async Task WithoutAFolder_TheDocumentGoesToTheUnsortedOne()
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceAsync(client, TestToken);
        var unsorted = await FolderNamedAsync(client, spaceId, "Non classés");

        var created = await CreateDocumentAsync(client, spaceId, TestToken);

        created.FolderId.ShouldBe(unsorted);
    }

    [Fact]
    public async Task TheDatabase_RefusesToDeleteAFolderThatHoldsADocument_AndKeepsTheDocument()
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceAsync(client, TestToken);
        var created = await CreateDocumentAsync(client, spaceId, TestToken);

        var refused = await Should.ThrowAsync<DbException>(() => Database.ExecuteAsync(
            $"""DELETE FROM library."Folders" WHERE "Id" = '{created.FolderId}'""",
            TestToken));

        // restrict_violation, which only RESTRICT raises: NO ACTION would answer 23503, and CASCADE nothing.
        refused.SqlState.ShouldBe("23001");
        (await CountDocumentsOfAsync(spaceId)).ShouldBe(1);
    }

    [Fact]
    public async Task ASpaceLeftWithoutFolders_GetsThemAtItsFirstDocument()
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceAsync(client, TestToken);
        await DeleteFoldersOfAsync(spaceId);

        var created = await CreateDocumentAsync(client, spaceId, TestToken);

        created.FolderId.ShouldBe(await FolderNamedAsync(client, spaceId, "Non classés"));
        (await Database.CountAsync($"""SELECT COUNT(*) FROM library."Folders" WHERE "SpaceId" = '{spaceId}'""", TestToken))
            .ShouldBe(5);
    }

    [Fact]
    public async Task ACreatedDocument_IsKeptForTheGameMasterAlone()
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceAsync(client, TestToken);

        var created = await CreateDocumentAsync(client, spaceId, TestToken);

        (await Database.QueryAsync($"""SELECT "Visibility" FROM library."Documents" WHERE "Id" = '{created.Id}'""", TestToken))
            .ShouldBe(["GM_ONLY"]);
    }

    [Fact]
    public async Task CreatingADocument_LeavesTheDateOfItsSpace()
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceAsync(client, TestToken);
        var before = await LastChangeOfAsync(spaceId);
        Clock.Advance(TimeSpan.FromMinutes(1));

        await CreateDocumentAsync(client, spaceId, TestToken);

        (await LastChangeOfAsync(spaceId)).ShouldBe(before);
    }

    [Fact]
    public async Task ADocumentAskedThroughAnotherSpaceOfTheCaller_IsAnsweredAsAnAbsentOne()
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceAsync(client, TestToken);
        var otherSpaceId = await CreateSpaceAsync(client, TestToken);
        var created = await CreateDocumentAsync(client, spaceId, TestToken);
        var absentId = Guid.CreateVersion7();

        using var crossed = await client.GetAsync(DocumentOf(otherSpaceId, created.Id), TestToken);
        using var absent = await client.GetAsync(DocumentOf(otherSpaceId, absentId), TestToken);

        crossed.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        absent.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var problem = await ApiJson.ReadProblemAsync(crossed, TestToken);
        problem.Code.ShouldBe("document.notFound");
        problem.BodyWithoutTraceId.Replace(created.Id.ToString(), "·", StringComparison.Ordinal)
            .ShouldBe((await ApiJson.ReadProblemAsync(absent, TestToken)).BodyWithoutTraceId
                .Replace(absentId.ToString(), "·", StringComparison.Ordinal));
    }

    [Fact]
    public async Task AFolderOfAnotherSpaceOfTheCaller_IsNotFound_AndNothingIsWritten()
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceAsync(client, TestToken);
        var otherSpaceId = await CreateSpaceAsync(client, TestToken);
        var foreignFolder = await FolderNamedAsync(client, otherSpaceId, "Personnages");

        using var response = await PostAsync(client, spaceId, new CreateDocumentRequest("Alpha", foreignFolder));

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await ApiJson.ReadProblemAsync(response, TestToken)).Code.ShouldBe("folder.notFound");
        (await Database.CountAsync("""SELECT COUNT(*) FROM library."Documents" """, TestToken)).ShouldBe(0);
    }

    [Fact]
    public async Task ACallerWithoutAnAccount_Answers401()
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceAsync(client, TestToken);
        var created = await CreateDocumentAsync(client, spaceId, TestToken);
        var anonymous = CreateClient();

        using var read = await anonymous.GetAsync(DocumentOf(spaceId, created.Id), TestToken);
        using var written = await PostAsync(anonymous, spaceId, new CreateDocumentRequest("Alpha", null));

        read.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        written.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await CountDocumentsOfAsync(spaceId)).ShouldBe(1);
    }

    [Fact]
    public async Task TheSameRequestSentTwiceWithOneKey_CreatesOneDocument_AndAnswersTheSame()
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceAsync(client, TestToken);

        using var first = await PostWithKeyAsync(client, spaceId, "sent-twice");
        using var second = await PostWithKeyAsync(client, spaceId, "sent-twice");

        first.StatusCode.ShouldBe(HttpStatusCode.Created);
        second.StatusCode.ShouldBe(HttpStatusCode.Created);
        (await CountDocumentsOfAsync(spaceId)).ShouldBe(1);
        (await ApiJson.ReadAsync<DocumentResponse>(second, TestToken))
            .ShouldBeEquivalentTo(await ApiJson.ReadAsync<DocumentResponse>(first, TestToken));
        second.Headers.Location.ShouldBe(first.Headers.Location);
        second.Headers.ETag.ShouldBe(first.Headers.ETag);
    }

    private static SaveDocumentContentRequest AContent() =>
        new(
            1,
            [new("TEXT", JsonElement.Parse("""[{"type":"paragraph","content":[{"type":"text","text":"Alpha"}]}]"""))]);

    private static Uri DocumentsOf(Guid spaceId) => new($"{_spacesRoute}/{spaceId}/documents", UriKind.Relative);

    private static Uri DocumentOf(Guid spaceId, Guid documentId) =>
        new($"{_spacesRoute}/{spaceId}/documents/{documentId}", UriKind.Relative);

    private static string AnAbsentDocument() => $"{Guid.CreateVersion7()}/{Guid.CreateVersion7()}";

    private static Task<HttpResponseMessage> PostAsync(HttpClient client, Guid spaceId, CreateDocumentRequest request) =>
        client.PostAsJsonAsync(DocumentsOf(spaceId), request, TestToken);

    private static async Task<HttpResponseMessage> PostWithKeyAsync(HttpClient client, Guid spaceId, string key)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, DocumentsOf(spaceId))
        {
            Content = JsonContent.Create(new CreateDocumentRequest("Alpha", null)),
        };
        request.Headers.Add("Idempotency-Key", key);

        return await client.SendAsync(request, TestToken);
    }

    private static async Task<Guid> CreateSpaceAsync(HttpClient client, CancellationToken cancellationToken)
    {
        using var response = await client.PostAsJsonAsync(
            _spacesRoute,
            new CreateSpaceRequest("Alpha", null, null, "CAMPAIGN"),
            cancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        return (await ApiJson.ReadAsync<SpaceResponse>(response, cancellationToken)).Id;
    }

    private static async Task<DocumentResponse> CreateDocumentAsync(
        HttpClient client,
        Guid spaceId,
        CancellationToken cancellationToken)
    {
        using var response = await client.PostAsJsonAsync(
            DocumentsOf(spaceId),
            new CreateDocumentRequest("Alpha", null),
            cancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        return await ApiJson.ReadAsync<DocumentResponse>(response, cancellationToken);
    }

    private static async Task<Guid> FolderNamedAsync(HttpClient client, Guid spaceId, string name)
    {
        using var response = await client.GetAsync(new Uri($"{_spacesRoute}/{spaceId}/folders", UriKind.Relative), TestToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        return (await ApiJson.ReadAsync<FoldersResponse>(response, TestToken)).Folders.Single(folder => folder.Name == name).Id;
    }

    private Task DeleteFoldersOfAsync(Guid spaceId) =>
        Database.ExecuteAsync($"""DELETE FROM library."Folders" WHERE "SpaceId" = '{spaceId}'""", TestToken);

    private Task<int> CountDocumentsOfAsync(Guid spaceId) =>
        Database.CountAsync($"""SELECT COUNT(*) FROM library."Documents" WHERE "SpaceId" = '{spaceId}'""", TestToken);

    private Task<IReadOnlyList<string>> LastChangeOfAsync(Guid spaceId) =>
        Database.QueryAsync($"""SELECT "LastChangedAt"::text FROM spaces."Spaces" WHERE "Id" = '{spaceId}'""", TestToken);

    private static async Task<string> GiveTheOwnerASpaceAsync(ForeignRecordScene scene) =>
        (await CreateSpaceAsync(scene.Owner.Client, scene.CancellationToken)).ToString();

    private static async Task<string> GiveTheOwnerADocumentAsync(ForeignRecordScene scene)
    {
        var spaceId = await CreateSpaceAsync(scene.Owner.Client, scene.CancellationToken);
        var document = await CreateDocumentAsync(scene.Owner.Client, spaceId, scene.CancellationToken);

        return $"{spaceId}/{document.Id}";
    }

    private static async Task<bool> HoldsNoDocumentAsync(ForeignRecordScene scene, string spaceId) =>
        await scene.Fixture.Database.CountAsync(
            $"""SELECT COUNT(*) FROM library."Documents" WHERE "SpaceId" = '{spaceId}'""",
            scene.CancellationToken) == 0;

    private static async Task<bool> IsStillThereAsync(ForeignRecordScene scene, string id)
    {
        using var response = await ReadAsOwnerAsync(scene, id);

        return response.StatusCode == HttpStatusCode.OK;
    }

    private static async Task<bool> IsStillEmptyAsync(ForeignRecordScene scene, string id)
    {
        using var response = await ReadAsOwnerAsync(scene, id);

        return response.StatusCode == HttpStatusCode.OK
            && (await ApiJson.ReadAsync<DocumentResponse>(response, scene.CancellationToken)).Blocks.Count == 0;
    }

    private static async Task<bool> KeepsItsTitleAsync(ForeignRecordScene scene, string id)
    {
        using var response = await ReadAsOwnerAsync(scene, id);

        return response.StatusCode == HttpStatusCode.OK
            && (await ApiJson.ReadAsync<DocumentResponse>(response, scene.CancellationToken)).Title == "Alpha";
    }

    private static Task<HttpResponseMessage> ReadAsOwnerAsync(ForeignRecordScene scene, string id)
    {
        string[] segments = id.Split('/');

        return scene.Owner.Client.GetAsync(
            DocumentOf(Guid.Parse(segments[0]), Guid.Parse(segments[1])),
            scene.CancellationToken);
    }
}
