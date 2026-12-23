using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Haversack.Api.Common.Contracts;
using Haversack.Api.Features.Library.Contracts.Responses;
using Haversack.Api.Features.Spaces.Contracts.Requests;
using Haversack.Api.Features.Spaces.Contracts.Responses;
using Haversack.Api.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace Haversack.Api.IntegrationTests.Http;

public sealed class PageBoundTests(ApiFixture fixture) : IntegrationTestBase(fixture)
{
    private const string _spacesRoute = "/api/v1/spaces";

    [Theory]
    [InlineData(_spacesRoute)]
    [InlineData(_spacesRoute + "/{spaceId}/folders/{folderId}/documents")]
    [InlineData("/api/v1/files")]
    [InlineData(AuthRoute + "/me/security-events")]
    [InlineData(AuthRoute + "/accounts")]
    [InlineData(AuthRoute + "/accounts/{userId}/security-events")]
    public async Task EveryList_ServesThePageAtTheLargestOffset_AndRefusesTheNextOne(string route)
    {
        var (client, _, session) = await SignInAsAdministratorAsync();
        var spaceId = await CreateSpaceAsync(client);
        var folderId = await ReadAFolderIdAsync(client, spaceId);
        string list = route
            .Replace("{spaceId}", spaceId.ToString(), StringComparison.Ordinal)
            .Replace("{folderId}", folderId.ToString(), StringComparison.Ordinal)
            .Replace("{userId}", session.UserId.ToString(), StringComparison.Ordinal);

        using var last = await client.GetAsync(
            new Uri($"{list}?page=21474837&pageSize=100", UriKind.Relative), TestToken);
        using var next = await client.GetAsync(
            new Uri($"{list}?page=21474838&pageSize=100", UriKind.Relative), TestToken);

        last.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ApiJson.ReadAsync<PagedResponse<JsonElement>>(last, TestToken)).Items.ShouldBeEmpty();
        next.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ApiJson.ReadProblemAsync(next, TestToken)).Code.ShouldBe("paging.invalid");
    }

    [Fact]
    public async Task APageWhoseOffsetWrapsRoundToZero_IsRefused_InsteadOfServingTheFirstRows()
    {
        var (client, _, _) = await SignInAsync();
        await CreateSpaceAsync(client);

        using var first = await client.GetAsync(new Uri($"{_spacesRoute}?pageSize=64", UriKind.Relative), TestToken);
        using var wrapped = await client.GetAsync(
            new Uri($"{_spacesRoute}?page=67108865&pageSize=64", UriKind.Relative), TestToken);

        first.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ApiJson.ReadAsync<PagedResponse<JsonElement>>(first, TestToken)).Items.ShouldNotBeEmpty();
        wrapped.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ApiJson.ReadProblemAsync(wrapped, TestToken)).Code.ShouldBe("paging.invalid");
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

    private static async Task<Guid> ReadAFolderIdAsync(HttpClient client, Guid spaceId)
    {
        using var response = await client.GetAsync(
            new Uri($"{_spacesRoute}/{spaceId}/folders", UriKind.Relative), TestToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        return (await ApiJson.ReadAsync<FoldersResponse>(response, TestToken)).Folders[0].Id;
    }
}
