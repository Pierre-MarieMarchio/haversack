using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Haversack.Api.Common.Contracts;
using Haversack.Api.Features.Spaces.Contracts.Requests;
using Haversack.Api.Features.Spaces.Contracts.Responses;
using Haversack.Api.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace Haversack.Api.IntegrationTests.Features.Spaces;

public sealed class SpaceListTests(ApiFixture fixture) : IntegrationTestBase(fixture)
{
    private const string _route = "/api/v1/spaces";

    [Fact]
    public async Task TheList_PutsTheLastChangedSpaceFirst_WhetherThatChangeIsItsCreationOrALaterOne()
    {
        var (client, _, _) = await SignInAsync();
        await CreateSpacesLastChangedInTurnBThenAThenCAsync(client);

        var page = await ListAsync(client);

        page.Items.Select(space => space.Name).ShouldBe(["C", "A", "B"]);
    }

    [Fact]
    public async Task TheList_SortedAscending_PutsTheLastChangedSpaceLast()
    {
        var (client, _, _) = await SignInAsync();
        await CreateSpacesLastChangedInTurnBThenAThenCAsync(client);

        var page = await ListAsync(client, "?sort=lastModifiedAt:asc");

        page.Items.Select(space => space.Name).ShouldBe(["B", "A", "C"]);
    }

    [Fact]
    public async Task TheRequestedPage_HoldsTheSpacesAtThatPlaceInTheOrder()
    {
        var (client, _, _) = await SignInAsync();
        await CreateSpacesLastChangedInTurnBThenAThenCAsync(client);

        var page = await ListAsync(client, "?page=2&pageSize=1");

        page.Items.Select(space => space.Name).ShouldBe(["A"]);
        page.PageSize.ShouldBe(1);
        page.TotalCount.ShouldBe(3);
    }

    [Fact]
    public async Task TheDatabase_HoldsTheIndexThatServesTheList()
    {
        var definitions = await Database.QueryAsync(
            DatabaseServer.IndexDefinitionSql("spaces", "Spaces", "IX_Spaces_OwnerId_LastChangedAt_Id"),
            TestToken);

        definitions.ShouldHaveSingleItem().ShouldEndWith("""("OwnerId", "LastChangedAt", "Id")""");
    }

    [Fact]
    public async Task AnotherAccountsSpaces_AreInNeitherTheListNorItsTotal()
    {
        var (owner, _, _) = await SignInAsync("owner");
        var (other, _, _) = await SignInAsync("other");
        var owned = await CreateSpaceAsync(owner, "Alpha");
        await CreateSpaceAsync(other, "Beta");

        var page = await ListAsync(owner);

        page.Items.ShouldBe([new SpaceSummaryResponse(owned, "Alpha", "CAMPAIGN")]);
        page.TotalCount.ShouldBe(1);
    }

    [Fact]
    public async Task AnAccountWithoutASpace_ReadsAnEmptyList()
    {
        var (other, _, _) = await SignInAsync("other");
        var (client, _, _) = await SignInAsync("newcomer");
        await CreateSpaceAsync(other, "Alpha");

        var page = await ListAsync(client);

        page.Items.ShouldBeEmpty();
        page.TotalCount.ShouldBe(0);
    }

    [Fact]
    public async Task WithoutAnAccount_TheListAnswers401()
    {
        var (signedIn, _, _) = await SignInAsync();
        await ListAsync(signedIn);

        using var response = await CreateClient().GetAsync(new Uri(_route, UriKind.Relative), TestToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("sort=name", "sort=lastModifiedAt", "sort.invalid")]
    [InlineData("pageSize=101", "pageSize=100", "paging.invalid")]
    [InlineData("page=0", "page=1", "paging.invalid")]
    [InlineData("paging=cursor", "paging=offset", "cursor.invalid")]
    public async Task ARequestOutsideTheContract_Answers400_WithItsCode(string refused, string accepted, string code)
    {
        var (client, _, _) = await SignInAsync();

        using var outside = await client.GetAsync(new Uri($"{_route}?{refused}", UriKind.Relative), TestToken);
        using var inside = await client.GetAsync(new Uri($"{_route}?{accepted}", UriKind.Relative), TestToken);

        inside.StatusCode.ShouldBe(HttpStatusCode.OK);
        outside.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ApiJson.ReadProblemAsync(outside, TestToken)).Code.ShouldBe(code);
    }

    [Fact]
    public async Task AnItem_CarriesItsIdItsNameAndItsType_AndNothingElse()
    {
        var (client, _, _) = await SignInAsync();
        await CreateSpaceAsync(client, "Alpha");

        using var response = await client.GetAsync(new Uri(_route, UriKind.Relative), TestToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestToken));
        body.RootElement.GetProperty("items")[0].EnumerateObject().Select(property => property.Name)
            .ShouldBe(["id", "name", "type"], ignoreOrder: true);
    }

    private static async Task<Guid> CreateSpaceAsync(HttpClient client, string name)
    {
        using var response = await client.PostAsJsonAsync(
            _route,
            new CreateSpaceRequest(name, "Some text", "Beta", "CAMPAIGN"),
            TestToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        return (await ApiJson.ReadAsync<SpaceResponse>(response, TestToken)).Id;
    }

    private static async Task<PagedResponse<SpaceSummaryResponse>> ListAsync(HttpClient client, string query = "")
    {
        using var response = await client.GetAsync(new Uri($"{_route}{query}", UriKind.Relative), TestToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        return await ApiJson.ReadAsync<PagedResponse<SpaceSummaryResponse>>(response, TestToken);
    }

    private async Task CreateSpacesLastChangedInTurnBThenAThenCAsync(HttpClient client)
    {
        var modifiedSinceItsCreation = await CreateSpaceAsync(client, "A");
        var createdBeforeThatModification = await CreateSpaceAsync(client, "B");
        var createdAfterThatModification = await CreateSpaceAsync(client, "C");
        await SetDatesAsync(modifiedSinceItsCreation, At(10, 0), lastModifiedAt: At(10, 30));
        await SetDatesAsync(createdBeforeThatModification, At(10, 20), lastModifiedAt: null);
        await SetDatesAsync(createdAfterThatModification, At(10, 40), lastModifiedAt: null);
    }

    private static DateTimeOffset At(int hour, int minute) => new(2026, 12, 1, hour, minute, 0, TimeSpan.Zero);

    private Task SetDatesAsync(Guid spaceId, DateTimeOffset createdAt, DateTimeOffset? lastModifiedAt)
    {
        var modification = lastModifiedAt is { } modifiedAt ? DatabaseServer.Literal(modifiedAt) : "NULL";

        return Database.ExecuteAsync(
            $"""
            UPDATE spaces."Spaces"
            SET "CreatedAt" = {DatabaseServer.Literal(createdAt)}, "LastModifiedAt" = {modification}
            WHERE "Id" = {DatabaseServer.Literal(spaceId)}
            """,
            TestToken);
    }
}
