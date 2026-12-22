using System.Net;
using System.Net.Http.Json;
using Haversack.Api.Features.Spaces.Contracts.Requests;
using Haversack.Api.Features.Spaces.Contracts.Responses;
using Haversack.Api.IntegrationTests.Infrastructure;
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
    public async Task NameBlank_Answers400_WithTheValidationProblem()
    {
        var (client, _, _) = await SignInAsync();

        using var response = await client.PostAsJsonAsync(_route, AValidRequest() with { Name = "   " }, TestToken);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ApiJson.ReadProblemAsync(response, TestToken)).Code.ShouldBe("request.validationFailed");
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
