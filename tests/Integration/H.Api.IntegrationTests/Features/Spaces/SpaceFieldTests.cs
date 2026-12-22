using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Haversack.Api.Features.Spaces.Contracts.Requests;
using Haversack.Api.Features.Spaces.Contracts.Responses;
using Haversack.Api.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Shouldly;
using Xunit;

namespace Haversack.Api.IntegrationTests.Features.Spaces;

public sealed class SpaceFieldTests(ApiFixture fixture) : IntegrationTestBase(fixture), IDeclaresForeignRecords
{
    private const string _route = "/api/v1/spaces";

    private const string _oneRoute = "api/v{version:apiVersion}/spaces/{spaceId:guid}";

    public static IEnumerable<ForeignRecord> ForeignRecords =>
    [
        new($"GET {_oneRoute}", GiveTheOwnerASpaceAsync, IsStillThereAsync),
        new($"HEAD {_oneRoute}", GiveTheOwnerASpaceAsync, IsStillThereAsync),
    ];

    [Fact]
    public async Task ASpace_IsCreatedWithEveryField_AndAnswersThemBack()
    {
        var (client, _, _) = await SignInAsync();

        using var response = await client.PostAsJsonAsync(_route, AValidRequest(), TestToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        var created = await ApiJson.ReadAsync<SpaceResponse>(response, TestToken);

        created.Name.ShouldBe("Alpha");
        created.Description.ShouldBe("Some text");
        created.GameSystem.ShouldBe("Alpha");
        created.Type.ShouldBe("ONE_SHOT");
    }

    [Fact]
    public async Task ACreatedSpace_IsReadAtItsLocation_AsItWasAnswered()
    {
        var (client, _, _) = await SignInAsync();

        using var response = await client.PostAsJsonAsync(_route, AValidRequest(), TestToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        response.Headers.ETag.ShouldNotBeNull();
        var created = await ApiJson.ReadAsync<SpaceResponse>(response, TestToken);
        response.Headers.Location!.ToString().ShouldEndWith($"{_route}/{created.Id}");

        using var read = await client.GetAsync(response.Headers.Location, TestToken);

        read.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ApiJson.ReadAsync<SpaceResponse>(read, TestToken)).ShouldBe(created);
        read.Headers.ETag.ShouldBe(response.Headers.ETag);
    }

    [Fact]
    public async Task TheEmptyIdentifier_Answers400_AsARefusedRequest()
    {
        var (client, _, _) = await SignInAsync();

        using var response = await client.GetAsync(new Uri($"{_route}/{Guid.Empty}", UriKind.Relative), TestToken);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ApiJson.ReadProblemAsync(response, TestToken)).Code.ShouldBe("request.validationFailed");
    }

    public static TheoryData<string, string?> RefusedFields => new()
    {
        { "name", "   " },
        { "name", new string('a', 101) },
        { "description", new string('a', 1001) },
        { "gameSystem", new string('a', 101) },
        { "type", null },
        { "type", "SIDE_QUEST" },
        { "type", "PERSONAL" },
    };

    [Theory]
    [MemberData(nameof(RefusedFields))]
    public async Task ARefusedField_Answers400_NamingThatFieldAlone(string field, string? value)
    {
        var (client, _, _) = await SignInAsync();
        var request = JsonSerializer.SerializeToNode(AValidRequest(), JsonSerializerOptions.Web)!.AsObject();

        if (value is null)
        {
            request.Remove(field);
        }
        else
        {
            request[field] = value;
        }

        using var response = await client.PostAsJsonAsync(_route, request, TestToken);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await ApiJson.ReadProblemAsync(response, TestToken);
        problem.Code.ShouldBe("request.validationFailed");
        JsonSerializer.Deserialize<ValidationProblemDetails>(problem.Body, JsonSerializerOptions.Web)!
            .Errors.Keys.ShouldBe([field]);
    }

    [Fact]
    public async Task AOneShot_IsStoredAsONE_SHOT()
    {
        var (client, _, _) = await SignInAsync();

        using var response = await client.PostAsJsonAsync(_route, AValidRequest(), TestToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var created = await ApiJson.ReadAsync<SpaceResponse>(response, TestToken);
        (await Database.QueryAsync($"""SELECT "Type" FROM spaces."Spaces" WHERE "Id" = '{created.Id}'""", TestToken))
            .ShouldBe(["ONE_SHOT"]);
    }

    [Fact]
    public async Task TheSameRequestSentTwiceWithOneKey_CreatesOneSpace_AndAnswersTheSame()
    {
        var (client, _, _) = await SignInAsync();

        using var first = await CreateWithKeyAsync(client, "sent-twice");
        using var second = await CreateWithKeyAsync(client, "sent-twice");

        first.StatusCode.ShouldBe(HttpStatusCode.Created);
        second.StatusCode.ShouldBe(HttpStatusCode.Created);
        (await Database.CountAsync("SELECT COUNT(*) FROM spaces.\"Spaces\"", TestToken)).ShouldBe(1);
        (await ApiJson.ReadAsync<SpaceResponse>(second, TestToken))
            .ShouldBe(await ApiJson.ReadAsync<SpaceResponse>(first, TestToken));
        second.Headers.Location.ShouldBe(first.Headers.Location);
        second.Headers.ETag.ShouldBe(first.Headers.ETag);
    }

    private static async Task<HttpResponseMessage> CreateWithKeyAsync(HttpClient client, string key)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, _route)
        {
            Content = JsonContent.Create(AValidRequest()),
        };
        request.Headers.Add("Idempotency-Key", key);

        return await client.SendAsync(request, TestToken);
    }

    private static CreateSpaceRequest AValidRequest() => new(
        "Alpha",
        "Some text",
        "Alpha",
        "ONE_SHOT");

    private static async Task<string> GiveTheOwnerASpaceAsync(ForeignRecordScene scene)
    {
        using var response = await scene.Owner.Client.PostAsJsonAsync(_route, AValidRequest(), scene.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        return (await ApiJson.ReadAsync<SpaceResponse>(response, scene.CancellationToken)).Id.ToString();
    }

    private static async Task<bool> IsStillThereAsync(ForeignRecordScene scene, string spaceId)
    {
        using var response = await scene.Owner.Client.GetAsync(
            new Uri($"{_route}/{spaceId}", UriKind.Relative),
            scene.CancellationToken);

        return response.StatusCode == HttpStatusCode.OK;
    }
}
