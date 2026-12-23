using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Haversack.Api.Features.Library.Contracts.Requests;
using Haversack.Api.Features.Library.Contracts.Responses;
using Haversack.Api.Features.Search.Contracts.Requests;
using Haversack.Api.Features.Search.Contracts.Responses;
using Haversack.Api.Features.Spaces.Contracts.Requests;
using Haversack.Api.Features.Spaces.Contracts.Responses;
using Haversack.Api.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace Haversack.Api.IntegrationTests.Features.Search;

public sealed class SearchTests(ApiFixture fixture) : IntegrationTestBase(fixture), IDeclaresForeignRecords
{
    private const string _spacesRoute = "/api/v1/spaces";

    private const string _searchRoute = "api/v{version:apiVersion}/spaces/{spaceId:guid}/search";

    public static IEnumerable<ForeignRecord> ForeignRecords =>
    [
        new($"POST {_searchRoute}", GiveTheOwnerASpaceWithADocumentAsync, StillHoldsItsDocumentAsync)
        {
            Body = _ => JsonContent.Create(new SearchRequest("Alpha")),
        },
    ];

    [Theory]
    [InlineData("For\u00EAt", "foret")]
    [InlineData("Fore\u0302t", "foret")]
    [InlineData("For\u00EAt", "Fore\u0302t")]
    [InlineData("L\u2019auberge du Pont", "l'auberge")]
    [InlineData("Le C\u0153ur", "coeur")]
    public async Task ATitle_IsFound_HoweverItsLettersAreWritten(string title, string searched)
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceWithDocumentsAsync(client, TestToken, title, "Alpha");

        var found = await SearchAsync(client, spaceId, searched);

        found.Results.Select(result => result.Title).ShouldBe([title]);
    }

    [Theory]
    [InlineData("10 %", "Taxe de 10 %", "Taxe de 10 pi\u00E8ces")]
    [InlineData("_", "a_b", "axb")]
    [InlineData("\\", "c\\d", "cd")]
    [InlineData("\uFF05", "Remise de 5 %", "Alpha")]
    public async Task NoCharacterOfTheText_IsAWildcard(string searched, string holding, string without)
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceWithDocumentsAsync(client, TestToken, holding, without);

        var found = await SearchAsync(client, spaceId, searched);

        found.Results.Select(result => result.Title).ShouldBe([holding]);
        found.TotalCount.ShouldBe(1);
    }

    [Fact]
    public async Task TheFirstTwentyByTitle_AreServed_WithTheTotalOfTheMatches()
    {
        var (client, _, _) = await SignInAsync();
        // Created last title first, and in two casings, so that neither the identifiers nor the titles as
        // written give the expected order.
        string[] titles = [.. Enumerable.Range(1, 23)
            .Select(number => number % 2 == 0 ? $"Garde {number:00}" : $"GARDE {number:00}")];
        var spaceId = await CreateSpaceWithDocumentsAsync(client, TestToken, [.. titles.Reverse(), "Alpha"]);

        var found = await SearchAsync(client, spaceId, "garde");

        found.Results.Select(result => result.Title).ShouldBe(titles[..20]);
        found.TotalCount.ShouldBe(23);
    }

    [Fact]
    public async Task DocumentsOfTheSameTitle_ComeInTheOrderOfTheirIdentifiers()
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceAsync(client, TestToken);
        List<Guid> created = [];

        for (int index = 0; index < 3; index++)
        {
            created.Add(await CreateDocumentAsync(client, spaceId, "Garde", TestToken));
        }

        // Dated and rewritten last, the first one is read last, from the table as from its index on the last change.
        await SetDatesAsync(created[1], At(10, 0), lastModifiedAt: null);
        await SetDatesAsync(created[2], At(11, 0), lastModifiedAt: null);
        await SetDatesAsync(created[0], At(12, 0), lastModifiedAt: null);

        var found = await SearchAsync(client, spaceId, "garde");

        found.Results.Select(result => result.Id).ShouldBe(created);
    }

    [Fact]
    public async Task ADocumentOfAnotherSpaceOfTheCaller_IsNeverFound()
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceAsync(client, TestToken);
        var otherSpaceId = await CreateSpaceAsync(client, TestToken);
        var searched = await CreateDocumentAsync(client, spaceId, "Varek", TestToken);
        await CreateDocumentAsync(client, otherSpaceId, "Varek", TestToken);

        var found = await SearchAsync(client, spaceId, "varek");

        found.Results.Select(result => result.Id).ShouldBe([searched]);
        found.TotalCount.ShouldBe(1);
    }

    [Fact]
    public async Task AResult_CarriesItsIdItsTitleAndItsLastChange_AndNothingElse()
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceAsync(client, TestToken);
        var modified = await CreateDocumentAsync(client, spaceId, "Alpha", TestToken);
        var untouched = await CreateDocumentAsync(client, spaceId, "Alphabet", TestToken);
        await SetDatesAsync(modified, At(10, 0), lastModifiedAt: At(10, 30));
        await SetDatesAsync(untouched, At(10, 20), lastModifiedAt: null);

        using var response = await PostAsync(client, spaceId, "alpha");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestToken));
        body.RootElement.EnumerateObject().Select(property => property.Name)
            .ShouldBe(["results", "totalCount"], ignoreOrder: true);
        var results = body.RootElement.GetProperty("results").EnumerateArray().ToList();
        results[0].EnumerateObject().Select(property => property.Name)
            .ShouldBe(["id", "title", "lastChangedAt"], ignoreOrder: true);
        results.Select(result => result.GetProperty("id").GetGuid()).ShouldBe([modified, untouched]);
        results.Select(result => result.GetProperty("title").GetString()).ShouldBe(["Alpha", "Alphabet"]);
        results.Select(result => result.GetProperty("lastChangedAt").GetDateTimeOffset())
            .ShouldBe([At(10, 30), At(10, 20)]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("a\0b")]
    [InlineData("\u0301")]
    [InlineData("\u00A8")]
    [InlineData("\u200B")]
    public async Task ATextThatNothingCanBeComparedWith_Answers400_OnItsField(string searched)
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceWithDocumentsAsync(client, TestToken, "Alpha");

        using var response = await PostAsync(client, spaceId, searched);

        await ShouldBeRefusedOnTheTextAsync(response);
    }

    [Theory]
    [InlineData("{\"text\":null}")]
    [InlineData("{}")]
    public async Task ABodyWithoutAText_Answers400(string body)
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceWithDocumentsAsync(client, TestToken, "Alpha");
        using var content = new StringContent(body, Encoding.UTF8, "application/json");

        using var response = await client.PostAsync(SearchOf(spaceId), content, TestToken);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ApiJson.ReadProblemAsync(response, TestToken)).Code.ShouldBe("request.validationFailed");
    }

    [Fact]
    public async Task AHundredCharactersAreSearched_AndOneMoreIsRefused()
    {
        var (client, _, _) = await SignInAsync();
        string title = new('a', 101);
        var spaceId = await CreateSpaceWithDocumentsAsync(client, TestToken, title);

        var found = await SearchAsync(client, spaceId, $"  {title[..100]}  ");
        using var refused = await PostAsync(client, spaceId, title);

        found.TotalCount.ShouldBe(1);
        await ShouldBeRefusedOnTheTextAsync(refused);
    }

    [Fact]
    public async Task TheSpaceOfAnotherAccount_IsAnsweredAsAnAbsentOne()
    {
        var (owner, _, _) = await SignInAsync("owner");
        var (intruder, _, _) = await SignInAsync("intruder");
        var spaceId = await CreateSpaceWithDocumentsAsync(owner, TestToken, "Alpha");
        var absentId = Guid.CreateVersion7();

        using var foreign = await PostAsync(intruder, spaceId, "alpha");
        using var absent = await PostAsync(intruder, absentId, "alpha");

        foreign.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        absent.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var problem = await ApiJson.ReadProblemAsync(foreign, TestToken);
        problem.Code.ShouldBe("space.notFound");
        problem.BodyWithoutTraceId.Replace(spaceId.ToString(), "·", StringComparison.Ordinal)
            .ShouldBe((await ApiJson.ReadProblemAsync(absent, TestToken)).BodyWithoutTraceId
                .Replace(absentId.ToString(), "·", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ACallerWithoutAnAccount_Answers401()
    {
        using var response = await PostAsync(CreateClient(), Guid.CreateVersion7(), "alpha");

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task TheSearchedText_IsInNoLog_WhateverTheAnswer()
    {
        const string searched = "Complot-de-Varek";
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceWithDocumentsAsync(client, TestToken, "Alpha");
        Fixture.Logs.Clear();

        using var found = await PostAsync(client, spaceId, searched);
        using var tooLong = await PostAsync(client, spaceId, searched + new string('x', 101));
        using var withNull = await PostAsync(client, spaceId, searched + "\0");
        using var absent = await PostAsync(client, Guid.CreateVersion7(), searched);

        new[] { found.StatusCode, tooLong.StatusCode, withNull.StatusCode, absent.StatusCode }.ShouldBe(
            [HttpStatusCode.OK, HttpStatusCode.BadRequest, HttpStatusCode.BadRequest, HttpStatusCode.NotFound]);
        var written = Fixture.Logs.Snapshot();
        written.Count(record => record.Category == CapturedLogs.RequestLogCategory && record.Carries("/search"))
            .ShouldBe(4, "The requests were not logged, so this search of the logs proves nothing.");
        written.Where(record => record.Carries(searched, StringComparison.OrdinalIgnoreCase))
            .ShouldBeEmpty("A log entry carries the searched text.");
    }

    private static Task<HttpResponseMessage> PostAsync(HttpClient client, Guid spaceId, string searched) =>
        client.PostAsJsonAsync(SearchOf(spaceId), new SearchRequest(searched), TestToken);

    private static Uri SearchOf(Guid spaceId) => new($"{_spacesRoute}/{spaceId}/search", UriKind.Relative);

    private static async Task<SearchResponse> SearchAsync(HttpClient client, Guid spaceId, string searched)
    {
        using var response = await PostAsync(client, spaceId, searched);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        return await ApiJson.ReadAsync<SearchResponse>(response, TestToken);
    }

    private static async Task ShouldBeRefusedOnTheTextAsync(HttpResponseMessage response)
    {
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await ApiJson.ReadProblemAsync(response, TestToken);
        problem.Code.ShouldBe("request.validationFailed");
        using var body = JsonDocument.Parse(problem.Body);
        body.RootElement.GetProperty("errors").EnumerateObject().Select(property => property.Name)
            .ShouldBe(["text"]);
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

    private static async Task<Guid> CreateSpaceWithDocumentsAsync(
        HttpClient client,
        CancellationToken cancellationToken,
        params string[] titles)
    {
        var spaceId = await CreateSpaceAsync(client, cancellationToken);

        foreach (string title in titles)
        {
            await CreateDocumentAsync(client, spaceId, title, cancellationToken);
        }

        return spaceId;
    }

    private static async Task<Guid> CreateDocumentAsync(
        HttpClient client,
        Guid spaceId,
        string title,
        CancellationToken cancellationToken)
    {
        using var response = await client.PostAsJsonAsync(
            new Uri($"{_spacesRoute}/{spaceId}/documents", UriKind.Relative),
            new CreateDocumentRequest(title, null),
            cancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        return (await ApiJson.ReadAsync<DocumentResponse>(response, cancellationToken)).Id;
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

    private static async Task<string> GiveTheOwnerASpaceWithADocumentAsync(ForeignRecordScene scene) =>
        $"{await CreateSpaceWithDocumentsAsync(scene.Owner.Client, scene.CancellationToken, "Alpha")}";

    private static async Task<bool> StillHoldsItsDocumentAsync(ForeignRecordScene scene, string id) =>
        (await SearchAsync(scene.Owner.Client, Guid.Parse(id), "alpha")).TotalCount == 1;
}
