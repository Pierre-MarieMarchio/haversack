using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Haversack.Api.Common.Contracts;
using Haversack.Api.Features.Library.Contracts.Requests;
using Haversack.Api.Features.Library.Contracts.Responses;
using Haversack.Api.Features.Spaces.Contracts.Requests;
using Haversack.Api.Features.Spaces.Contracts.Responses;
using Haversack.Api.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace Haversack.Api.IntegrationTests.Features.Library;

public sealed class DocumentListTests(ApiFixture fixture) : IntegrationTestBase(fixture), IDeclaresForeignRecords
{
    private const string _spacesRoute = "/api/v1/spaces";

    private const string _listRoute = "api/v{version:apiVersion}/spaces/{spaceId:guid}/folders/{folderId:guid}/documents";

    public static IEnumerable<ForeignRecord> ForeignRecords =>
    [
        new($"GET {_listRoute}", GiveTheOwnerAFolderWithADocumentAsync, StillHoldsItsDocumentAsync)
        {
            AbsentId = () => $"{Guid.CreateVersion7()}/{Guid.CreateVersion7()}",
        },
    ];

    [Fact]
    public async Task TheList_PutsTheLastChangedDocumentFirst_WhetherThatChangeIsItsCreationOrALaterOne()
    {
        var (client, _, _) = await SignInAsync();
        var (spaceId, folderId) = await CreateSpaceAndFolderAsync(client, TestToken);
        var modifiedSinceItsCreation = await CreateDocumentAsync(client, spaceId, folderId, TestToken);
        var createdBeforeThatModification = await CreateDocumentAsync(client, spaceId, folderId, TestToken);
        var createdAfterThatModification = await CreateDocumentAsync(client, spaceId, folderId, TestToken);
        await SetDatesAsync(modifiedSinceItsCreation, At(10, 0), lastModifiedAt: At(10, 30));
        await SetDatesAsync(createdBeforeThatModification, At(10, 20), lastModifiedAt: null);
        await SetDatesAsync(createdAfterThatModification, At(10, 40), lastModifiedAt: null);

        var page = await ListAsync(client, spaceId, folderId);

        page.Items.Select(document => document.Id)
            .ShouldBe([createdAfterThatModification, modifiedSinceItsCreation, createdBeforeThatModification]);
    }

    [Fact]
    public async Task DocumentsChangedAtTheSameInstant_KeepOneOrderFromPageToPage()
    {
        var (client, _, _) = await SignInAsync();
        var (spaceId, folderId) = await CreateSpaceAndFolderAsync(client, TestToken);
        var created = await CreateDocumentsAsync(client, spaceId, folderId, 3);

        foreach (var documentId in created)
        {
            await SetDatesAsync(documentId, At(10, 0), lastModifiedAt: null);
        }

        var served = await ReadPagesAsync(client, spaceId, folderId, pageSize: 1, pages: 3);

        served.ShouldBe(created.OrderByDescending(id => id.ToString(), StringComparer.Ordinal));
    }

    [Fact]
    public async Task EveryDocumentOfTheFolder_IsServedOnce_AcrossThePages_AndCounted()
    {
        var (client, _, _) = await SignInAsync();
        var (spaceId, folderId) = await CreateSpaceAndFolderAsync(client, TestToken);
        var created = await CreateDocumentsAsync(client, spaceId, folderId, 5);

        var first = await ListAsync(client, spaceId, folderId, "?pageSize=2");
        var served = await ReadPagesAsync(client, spaceId, folderId, pageSize: 2, pages: 3);

        first.TotalCount.ShouldBe(5);
        first.TotalPages.ShouldBe(3);
        served.ShouldBe(created, ignoreOrder: true);
    }

    [Fact]
    public async Task APage_HoldsTwentyDocuments_WhenNoSizeIsAsked()
    {
        var (client, _, _) = await SignInAsync();
        var (spaceId, folderId) = await CreateSpaceAndFolderAsync(client, TestToken);
        await CreateDocumentsAsync(client, spaceId, folderId, 21);

        var page = await ListAsync(client, spaceId, folderId);

        page.Items.Count.ShouldBe(20);
        page.PageSize.ShouldBe(20);
        page.TotalPages.ShouldBe(2);
    }

    [Fact]
    public async Task APageBeyondTheLast_IsEmpty_AndStillCounts()
    {
        var (client, _, _) = await SignInAsync();
        var (spaceId, folderId) = await CreateSpaceAndFolderAsync(client, TestToken);
        await CreateDocumentsAsync(client, spaceId, folderId, 2);

        var page = await ListAsync(client, spaceId, folderId, "?page=3&pageSize=1");

        page.Items.ShouldBeEmpty();
        page.TotalCount.ShouldBe(2);
        page.TotalPages.ShouldBe(2);
    }

    [Fact]
    public async Task AnEmptyFolder_AnswersAnEmptyPage()
    {
        var (client, _, _) = await SignInAsync();
        var (spaceId, folderId) = await CreateSpaceAndFolderAsync(client, TestToken);

        var page = await ListAsync(client, spaceId, folderId);

        page.Items.ShouldBeEmpty();
        page.TotalCount.ShouldBe(0);
    }

    [Theory]
    [InlineData("sort=title", "sort=lastModifiedAt", "sort.invalid")]
    [InlineData("pageSize=101", "pageSize=100", "paging.invalid")]
    [InlineData("page=0", "page=1", "paging.invalid")]
    [InlineData("paging=cursor", "paging=offset", "cursor.invalid")]
    public async Task ARequestOutsideTheContract_Answers400_WithItsCode(string refused, string accepted, string code)
    {
        var (client, _, _) = await SignInAsync();
        var (spaceId, folderId) = await CreateSpaceAndFolderAsync(client, TestToken);

        using var outside = await client.GetAsync(ListOf(spaceId, folderId, $"?{refused}"), TestToken);
        using var inside = await client.GetAsync(ListOf(spaceId, folderId, $"?{accepted}"), TestToken);

        inside.StatusCode.ShouldBe(HttpStatusCode.OK);
        outside.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ApiJson.ReadProblemAsync(outside, TestToken)).Code.ShouldBe(code);
    }

    [Fact]
    public async Task TheList_HoldsNoDocumentOfAnotherFolderNorOfAnotherSpace()
    {
        var (client, _, _) = await SignInAsync();
        var (spaceId, folderId) = await CreateSpaceAndFolderAsync(client, TestToken);
        var (otherSpaceId, otherSpaceFolderId) = await CreateSpaceAndFolderAsync(client, TestToken);
        var listed = await CreateDocumentAsync(client, spaceId, folderId, TestToken);
        await CreateDocumentAsync(client, spaceId, await FolderNamedAsync(client, spaceId, "Notes", TestToken), TestToken);
        var strayed = await CreateDocumentAsync(client, otherSpaceId, otherSpaceFolderId, TestToken);
        // No route writes such a row: it is what shows that the space is asked for along with the folder.
        await Database.ExecuteAsync(
            $"""UPDATE library."Documents" SET "FolderId" = '{folderId}' WHERE "Id" = '{strayed}'""",
            TestToken);

        var page = await ListAsync(client, spaceId, folderId);

        page.Items.Select(document => document.Id).ShouldBe([listed]);
        page.TotalCount.ShouldBe(1);
    }

    [Fact]
    public async Task AnItem_CarriesItsIdItsTitleAndItsDates_AndNothingElse()
    {
        var (client, _, _) = await SignInAsync();
        var (spaceId, folderId) = await CreateSpaceAndFolderAsync(client, TestToken);
        await CreateDocumentAsync(client, spaceId, folderId, TestToken);

        using var response = await client.GetAsync(ListOf(spaceId, folderId), TestToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestToken));
        body.RootElement.GetProperty("items")[0].EnumerateObject().Select(property => property.Name)
            .ShouldBe(["id", "title", "createdAt", "lastModifiedAt"], ignoreOrder: true);
    }

    [Fact]
    public async Task AFolderOfAnotherSpaceOfTheCaller_IsAnsweredAsAnAbsentOne()
    {
        var (client, _, _) = await SignInAsync();
        var (spaceId, folderId) = await CreateSpaceAndFolderAsync(client, TestToken);
        var (otherSpaceId, _) = await CreateSpaceAndFolderAsync(client, TestToken);
        await CreateDocumentAsync(client, spaceId, folderId, TestToken);
        var absentId = Guid.CreateVersion7();

        using var crossed = await client.GetAsync(ListOf(otherSpaceId, folderId), TestToken);
        using var absent = await client.GetAsync(ListOf(otherSpaceId, absentId), TestToken);

        crossed.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        absent.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var problem = await ApiJson.ReadProblemAsync(crossed, TestToken);
        problem.Code.ShouldBe("folder.notFound");
        problem.BodyWithoutTraceId.Replace(folderId.ToString(), "·", StringComparison.Ordinal)
            .ShouldBe((await ApiJson.ReadProblemAsync(absent, TestToken)).BodyWithoutTraceId
                .Replace(absentId.ToString(), "·", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ACallerWithoutAnAccount_Answers401()
    {
        var (client, _, _) = await SignInAsync();
        var (spaceId, folderId) = await CreateSpaceAndFolderAsync(client, TestToken);

        using var response = await CreateClient().GetAsync(ListOf(spaceId, folderId), TestToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    private static Uri ListOf(Guid spaceId, Guid folderId, string query = "") =>
        new($"{_spacesRoute}/{spaceId}/folders/{folderId}/documents{query}", UriKind.Relative);

    private static async Task<PagedResponse<DocumentSummaryResponse>> ListAsync(
        HttpClient client,
        Guid spaceId,
        Guid folderId,
        string query = "")
    {
        using var response = await client.GetAsync(ListOf(spaceId, folderId, query), TestToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        return await ApiJson.ReadAsync<PagedResponse<DocumentSummaryResponse>>(response, TestToken);
    }

    private static async Task<List<Guid>> ReadPagesAsync(
        HttpClient client,
        Guid spaceId,
        Guid folderId,
        int pageSize,
        int pages)
    {
        var served = new List<Guid>();

        for (int page = 1; page <= pages; page++)
        {
            var read = await ListAsync(client, spaceId, folderId, $"?page={page}&pageSize={pageSize}");
            served.AddRange(read.Items.Select(document => document.Id));
        }

        return served;
    }

    private static async Task<(Guid SpaceId, Guid FolderId)> CreateSpaceAndFolderAsync(
        HttpClient client,
        CancellationToken cancellationToken)
    {
        using var response = await client.PostAsJsonAsync(
            _spacesRoute,
            new CreateSpaceRequest("Alpha", null, null, "CAMPAIGN"),
            cancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var spaceId = (await ApiJson.ReadAsync<SpaceResponse>(response, cancellationToken)).Id;

        return (spaceId, await FolderNamedAsync(client, spaceId, "Personnages", cancellationToken));
    }

    private static async Task<Guid> FolderNamedAsync(
        HttpClient client,
        Guid spaceId,
        string name,
        CancellationToken cancellationToken)
    {
        using var response = await client.GetAsync(
            new Uri($"{_spacesRoute}/{spaceId}/folders", UriKind.Relative),
            cancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        return (await ApiJson.ReadAsync<FoldersResponse>(response, cancellationToken))
            .Folders.Single(folder => folder.Name == name).Id;
    }

    private static async Task<Guid> CreateDocumentAsync(
        HttpClient client,
        Guid spaceId,
        Guid folderId,
        CancellationToken cancellationToken)
    {
        using var response = await client.PostAsJsonAsync(
            new Uri($"{_spacesRoute}/{spaceId}/documents", UriKind.Relative),
            new CreateDocumentRequest("Alpha", folderId),
            cancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        return (await ApiJson.ReadAsync<DocumentResponse>(response, cancellationToken)).Id;
    }

    private static async Task<List<Guid>> CreateDocumentsAsync(HttpClient client, Guid spaceId, Guid folderId, int count)
    {
        var created = new List<Guid>();

        for (int index = 0; index < count; index++)
        {
            created.Add(await CreateDocumentAsync(client, spaceId, folderId, TestToken));
        }

        return created;
    }

    private static DateTimeOffset At(int hour, int minute) => new(2026, 12, 1, hour, minute, 0, TimeSpan.Zero);

    private Task SetDatesAsync(Guid documentId, DateTimeOffset createdAt, DateTimeOffset? lastModifiedAt)
    {
        var modification = lastModifiedAt is { } modifiedAt ? DatabaseServer.Literal(modifiedAt) : "NULL";

        return Database.ExecuteAsync(
            $"""
            UPDATE library."Documents"
            SET "CreatedAt" = {DatabaseServer.Literal(createdAt)}, "LastModifiedAt" = {modification}
            WHERE "Id" = {DatabaseServer.Literal(documentId)}
            """,
            TestToken);
    }

    private static async Task<string> GiveTheOwnerAFolderWithADocumentAsync(ForeignRecordScene scene)
    {
        var (spaceId, folderId) = await CreateSpaceAndFolderAsync(scene.Owner.Client, scene.CancellationToken);
        await CreateDocumentAsync(scene.Owner.Client, spaceId, folderId, scene.CancellationToken);

        return $"{spaceId}/{folderId}";
    }

    private static async Task<bool> StillHoldsItsDocumentAsync(ForeignRecordScene scene, string id)
    {
        string[] segments = id.Split('/');

        var page = await ListAsync(scene.Owner.Client, Guid.Parse(segments[0]), Guid.Parse(segments[1]));

        return page.TotalCount == 1;
    }
}
