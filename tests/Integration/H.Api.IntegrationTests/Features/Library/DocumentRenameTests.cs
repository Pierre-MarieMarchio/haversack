using System.Net;
using System.Net.Http.Json;
using System.Text;
using Haversack.Api.Common.Contracts;
using Haversack.Api.Features.Library.Contracts.Requests;
using Haversack.Api.Features.Library.Contracts.Responses;
using Haversack.Api.Features.Search.Contracts.Requests;
using Haversack.Api.Features.Search.Contracts.Responses;
using Haversack.Api.Features.Spaces.Contracts.Requests;
using Haversack.Api.Features.Spaces.Contracts.Responses;
using Haversack.Api.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.TestHost;
using Shouldly;
using Xunit;

namespace Haversack.Api.IntegrationTests.Features.Library;

public sealed class DocumentRenameTests(ApiFixture fixture) : IntegrationTestBase(fixture)
{
    private const string _spacesRoute = "/api/v1/spaces";

    private const string _oldTitle = "Ancien donjon";

    private const string _newTitle = "Tour noire";

    [Fact]
    public async Task TheNewTitle_IsReadBack_ListedAndFound_AndTheOldOneIsFoundNoMore()
    {
        var document = await ADocumentAsync();
        string version = await VersionOfAsync(document);

        using var renamed = await RenameAsync(document, BodyOf(_newTitle), version);

        renamed.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await renamed.Content.ReadAsByteArrayAsync(TestToken)).ShouldBeEmpty();
        var (read, after) = await ReadAsync(document);
        read.Title.ShouldBe(_newTitle);
        renamed.Headers.ETag!.ToString().ShouldBe(after);
        after.ShouldNotBe(version);
        (await ListedTitlesAsync(document, read.FolderId)).ShouldBe([_newTitle]);
        (await FoundTitlesAsync(document, "tour")).ShouldBe([_newTitle]);
        (await FoundTitlesAsync(document, "donjon")).ShouldBeEmpty();
    }

    [Theory]
    [InlineData("""{"title":""}""")]
    [InlineData("""{"title":"   "}""")]
    [InlineData("""{"title":null}""")]
    public async Task ABlankTitle_Answers400_NamingTheTitle_AndKeepsTheOneStored(string body) =>
        await ShouldRefuseTheTitleAsync(body);

    [Fact]
    public async Task ATitleOf501Characters_Answers400_NamingTheTitle_AndKeepsTheOneStored() =>
        await ShouldRefuseTheTitleAsync(BodyOf(new string('a', 501)));

    [Fact]
    public async Task ATitleOf500CharactersWithEdgeSpaces_IsSavedWithoutThem()
    {
        var document = await ADocumentAsync();
        string title = new('a', 500);

        using var renamed = await RenameAsync(document, BodyOf($"  {title}  "), await VersionOfAsync(document));

        renamed.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await ReadAsync(document)).Document.Title.ShouldBe(title);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"title":"Ancien donjon"}""")]
    [InlineData("""{"title":"  Ancien donjon "}""")]
    public async Task APatchThatChangesNothing_KeepsTheETagAndTheDate(string body)
    {
        var document = await ADocumentAsync();
        var (before, version) = await ReadAsync(document);
        Clock.Advance(TimeSpan.FromMinutes(1));

        using var response = await RenameAsync(document, body, version);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        response.Headers.ETag!.ToString().ShouldBe(version);
        var (after, versionAfter) = await ReadAsync(document);
        versionAfter.ShouldBe(version);
        after.Title.ShouldBe(before.Title);
        after.LastModifiedAt.ShouldBe(before.LastModifiedAt);
    }

    [Theory]
    [InlineData("""{"titel":"Tour noire"}""")]
    [InlineData("""{"hasTitle":true}""")]
    [InlineData("""{"title":"Tour noire","hasTitle":false}""")]
    [InlineData("""{"title":"Tour noire","visibility":"PLAYERS"}""")]
    public async Task AnUnknownMember_Answers400_AndLeavesTheDocumentAsItWas(string body)
    {
        var document = await ADocumentAsync();
        string version = await VersionOfAsync(document);

        await ShouldChangeNothingAsync(
            document,
            () => RenameAsync(document, body, version),
            HttpStatusCode.BadRequest,
            "request.validationFailed");
    }

    [Fact]
    public async Task TheMergePatchTypeOfRfc7396_IsAcceptedToo()
    {
        var document = await ADocumentAsync();

        using var renamed = await RenameAsync(
            document,
            BodyOf(_newTitle),
            await VersionOfAsync(document),
            "application/merge-patch+json");

        renamed.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await ReadAsync(document)).Document.Title.ShouldBe(_newTitle);
    }

    [Fact]
    public async Task ARename_KeepsTheContent_AndDatesTheDocument_ButNeitherTheDateNorTheOrderOfTheSpaces()
    {
        var document = await ADocumentAsync();
        using var written = await SaveContentAsync(document, await VersionOfAsync(document));
        written.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        Clock.Advance(TimeSpan.FromMinutes(1));
        await CreateSpaceAsync(document.Client);
        string listedBefore = await ListedSpacesAsync(document.Client);
        var datesBefore = await SpaceDatesAsync();
        var (before, version) = await ReadAsync(document);
        Clock.Advance(TimeSpan.FromMinutes(1));

        using var renamed = await RenameAsync(document, BodyOf(_newTitle), version);

        renamed.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var after = (await ReadAsync(document)).Document;
        after.Blocks.Select(block => block.Content.GetRawText())
            .ShouldBe(before.Blocks.Select(block => block.Content.GetRawText()));
        after.LastModifiedAt.ShouldBe(Clock.GetUtcNow());
        (await ListedSpacesAsync(document.Client)).ShouldBe(listedBefore);
        (await SpaceDatesAsync()).ShouldBe(datesBefore);
    }

    [Fact]
    public async Task ADocument_MayTakeTheTitleOfItsNeighbour()
    {
        var document = await ADocumentAsync();
        var neighbour = await AnotherDocumentOfTheSpaceAsync(document, _newTitle);

        using var renamed = await RenameAsync(document, BodyOf(_newTitle), await VersionOfAsync(document));

        renamed.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await ReadAsync(document)).Document.Title.ShouldBe((await ReadAsync(neighbour)).Document.Title);
    }

    [Theory]
    [InlineData("""{"title":"Phare"}""")]
    [InlineData("{}")]
    public async Task AVersionChangedSinceItWasRead_Answers412_AndLeavesTheDocumentAsItWas(string body)
    {
        var document = await ADocumentAsync();
        string read = await VersionOfAsync(document);
        using var first = await RenameAsync(document, BodyOf(_newTitle), read);
        first.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        await ShouldChangeNothingAsync(
            document,
            () => RenameAsync(document, body, read),
            HttpStatusCode.PreconditionFailed,
            "precondition.failed");
    }

    [Fact]
    public async Task ARenameNamingNoVersion_Answers428_AndLeavesTheDocumentAsItWas()
    {
        var document = await ADocumentAsync();

        await ShouldChangeNothingAsync(
            document,
            () => RenameAsync(document, BodyOf(_newTitle), ifMatch: null),
            HttpStatusCode.PreconditionRequired,
            "precondition.required");
    }

    [Fact]
    public async Task ADocumentOfAnotherSpace_Answers404_AndKeepsItsTitle()
    {
        var document = await ADocumentAsync();
        var crossed = document with { SpaceId = await CreateSpaceAsync(document.Client) };
        string version = await VersionOfAsync(document);

        await ShouldChangeNothingAsync(
            document,
            () => RenameAsync(crossed, BodyOf(_newTitle), version),
            HttpStatusCode.NotFound,
            "document.notFound");
    }

    [Fact]
    public async Task AnyVersionOfAnAbsentDocument_Answers412()
    {
        var document = await ADocumentAsync();

        using var response = await RenameAsync(document with { Id = Guid.CreateVersion7() }, "{}", "*");

        response.StatusCode.ShouldBe(HttpStatusCode.PreconditionFailed);
    }

    [Fact]
    public async Task ATitleAndAContentSentAtOnce_FromOneVersion_GiveOne204AndOne409_AndNothingOfTheLoser()
    {
        var document = await ADocumentAsync();
        string version = await VersionOfAsync(document);
        var bothHaveRead = new Rendezvous(2);
        await using var host = Fixture.Factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(
            services => HeldDocumentRepository.HoldEveryReadUntil(services, bothHaveRead)));
        using var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = document.Client.DefaultRequestHeaders.Authorization;
        var held = document with { Client = client };

        var responses = await Task.WhenAll(
            RenameAsync(held, BodyOf(_newTitle), version),
            SaveContentAsync(held, version));

        responses.Select(response => response.StatusCode)
            .ShouldBe([HttpStatusCode.NoContent, HttpStatusCode.Conflict], ignoreOrder: true);
        bool isRenamed = responses[0].StatusCode == HttpStatusCode.NoContent;
        (await ApiJson.ReadProblemAsync(responses[isRenamed ? 1 : 0], TestToken)).Code.ShouldBe("concurrency.conflict");
        var read = (await ReadAsync(document)).Document;
        read.Title.ShouldBe(isRenamed ? _newTitle : _oldTitle);
        read.Blocks.Count.ShouldBe(isRenamed ? 0 : 1);

        foreach (var response in responses)
        {
            response.Dispose();
        }
    }

    private sealed record Target(HttpClient Client, Guid SpaceId, Guid Id)
    {
        public Uri Uri => new($"{_spacesRoute}/{SpaceId}/documents/{Id}", UriKind.Relative);

        public Uri ContentUri => new($"{_spacesRoute}/{SpaceId}/documents/{Id}/content", UriKind.Relative);
    }

    private static string BodyOf(string title) => $$"""{"title":"{{title}}"}""";

    private static Task<HttpResponseMessage> RenameAsync(
        Target document,
        string body,
        string? ifMatch,
        string mediaType = "application/json") =>
        SendAsync(document.Client, HttpMethod.Patch, document.Uri, new StringContent(body, Encoding.UTF8, mediaType), ifMatch);

    private static Task<HttpResponseMessage> SaveContentAsync(Target document, string ifMatch) =>
        SendAsync(
            document.Client,
            HttpMethod.Put,
            document.ContentUri,
            new StringContent(
                """{"contentFormat":1,"blocks":[{"type":"TEXT","content":[{"type":"paragraph"}]}]}""",
                Encoding.UTF8,
                "application/json"),
            ifMatch);

    private static async Task<HttpResponseMessage> SendAsync(
        HttpClient client,
        HttpMethod method,
        Uri uri,
        HttpContent content,
        string? ifMatch)
    {
        using var request = new HttpRequestMessage(method, uri) { Content = content };

        if (ifMatch is not null)
        {
            request.Headers.Add("If-Match", ifMatch);
        }

        return await client.SendAsync(request, TestToken);
    }

    private async Task ShouldRefuseTheTitleAsync(string body)
    {
        var document = await ADocumentAsync();
        string version = await VersionOfAsync(document);

        var problem = await ShouldChangeNothingAsync(
            document,
            () => RenameAsync(document, body, version),
            HttpStatusCode.BadRequest,
            "request.validationFailed");

        problem.ShouldContain("\"title\"");
    }

    private async Task<string> ShouldChangeNothingAsync(
        Target document,
        Func<Task<HttpResponseMessage>> send,
        HttpStatusCode status,
        string code)
    {
        var (before, versionBefore) = await ReadAsync(document);
        Clock.Advance(TimeSpan.FromMinutes(1));

        using var response = await send();

        response.StatusCode.ShouldBe(status);
        var problem = await ApiJson.ReadProblemAsync(response, TestToken);
        problem.Code.ShouldBe(code);
        var (after, versionAfter) = await ReadAsync(document);
        versionAfter.ShouldBe(versionBefore);
        after.Title.ShouldBe(before.Title);
        after.LastModifiedAt.ShouldBe(before.LastModifiedAt);

        return problem.Body;
    }

    private async Task<Target> ADocumentAsync()
    {
        var (client, _, _) = await SignInAsync();

        return await CreateDocumentAsync(client, await CreateSpaceAsync(client), _oldTitle);
    }

    private static Task<Target> AnotherDocumentOfTheSpaceAsync(Target document, string title) =>
        CreateDocumentAsync(document.Client, document.SpaceId, title);

    private static async Task<Target> CreateDocumentAsync(HttpClient client, Guid spaceId, string title)
    {
        using var response = await client.PostAsJsonAsync(
            new Uri($"{_spacesRoute}/{spaceId}/documents", UriKind.Relative),
            new CreateDocumentRequest(title, null),
            TestToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        return new Target(client, spaceId, (await ApiJson.ReadAsync<DocumentResponse>(response, TestToken)).Id);
    }

    private static async Task<(DocumentResponse Document, string Version)> ReadAsync(Target document)
    {
        using var response = await document.Client.GetAsync(document.Uri, TestToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        return (await ApiJson.ReadAsync<DocumentResponse>(response, TestToken), response.Headers.ETag!.ToString());
    }

    private static async Task<string> VersionOfAsync(Target document) => (await ReadAsync(document)).Version;

    private static async Task<IEnumerable<string>> ListedTitlesAsync(Target document, Guid folderId)
    {
        using var response = await document.Client.GetAsync(
            new Uri($"{_spacesRoute}/{document.SpaceId}/folders/{folderId}/documents", UriKind.Relative),
            TestToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        return (await ApiJson.ReadAsync<PagedResponse<DocumentSummaryResponse>>(response, TestToken))
            .Items.Select(item => item.Title);
    }

    private static async Task<IEnumerable<string>> FoundTitlesAsync(Target document, string searched)
    {
        using var response = await document.Client.PostAsJsonAsync(
            new Uri($"{_spacesRoute}/{document.SpaceId}/search", UriKind.Relative),
            new SearchRequest(searched),
            TestToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        return (await ApiJson.ReadAsync<SearchResponse>(response, TestToken)).Results.Select(result => result.Title);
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

    private static Task<string> ListedSpacesAsync(HttpClient client) =>
        client.GetStringAsync(new Uri(_spacesRoute, UriKind.Relative), TestToken);

    private Task<IReadOnlyList<string>> SpaceDatesAsync() =>
        Database.QueryAsync("""SELECT "LastChangedAt"::text FROM spaces."Spaces" ORDER BY "Id" """, TestToken);
}
