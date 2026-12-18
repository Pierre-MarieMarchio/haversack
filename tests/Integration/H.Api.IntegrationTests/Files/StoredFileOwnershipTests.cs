using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Haversack.Api.Common.Contracts;
using Haversack.Api.Features.Files.Contracts.Requests;
using Haversack.Api.Features.Files.Contracts.Responses;
using Haversack.Api.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace Haversack.Api.IntegrationTests.Files;

public sealed class StoredFileOwnershipTests(ApiFixture fixture) : IntegrationTestBase(fixture), IDeclaresForeignRecords
{
    private const string _filesRoute = "/api/v1/files";

    private const string _fileRoute = "api/v{version:apiVersion}/files/{fileId:guid}";

    public static IEnumerable<ForeignRecord> ForeignRecords =>
    [
        new($"GET {_fileRoute}", GiveTheOwnerAFileAsync, IsStillThereAsync),
        new($"HEAD {_fileRoute}", GiveTheOwnerAFileAsync, IsStillThereAsync),
        new($"GET {_fileRoute}/content", GiveTheOwnerAFileAsync, IsStillThereAsync),
        new($"POST {_fileRoute}/confirm", GiveTheOwnerAFileAsync, IsStillThereAsync),
        new($"PUT {_fileRoute}/tags", GiveTheOwnerAFileAsync, IsStillThereAsync)
        {
            Body = _ => JsonContent.Create(new ReplaceStoredFileTagsRequest(["intruded"])),
        },
        new($"DELETE {_fileRoute}", GiveTheOwnerAFileAsync, IsStillThereAsync),
    ];

    [Fact]
    public async Task TheDownloadEndpoint_TellsItsOwnerToWaitAndTellsAStrangerNothing()
    {
        var (owner, _, _) = await SignInAsync("owner");
        var (intruder, _, _) = await SignInAsync("intruder");

        var registered = await RegisterFileAsync(owner);
        var content = new Uri($"{_filesRoute}/{registered.Id}/content", UriKind.Relative);

        using var toItsOwner = await owner.GetAsync(content, TestToken);
        using var toAStranger = await intruder.GetAsync(content, TestToken);

        toItsOwner.StatusCode.ShouldBe(
            HttpStatusCode.Conflict,
            "the deposit was never confirmed, so its owner is refused a grant for a key that may " +
            "hold nothing — and told so.");

        toAStranger.StatusCode.ShouldBe(
            HttpStatusCode.NotFound,
            "a stranger learns nothing, not even that the id is one this installation has heard of.");
    }

    [Fact]
    public async Task UnderAWildcardPrecondition_AForeignFileAndAMissingFileAnswerIdentically()
    {
        var (owner, _, _) = await SignInAsync("owner");
        var (intruder, _, _) = await SignInAsync("intruder");

        var registered = await RegisterFileAsync(owner);

        using var toAForeignFile = await ConfirmWithWildcardAsync(intruder, registered.Id);
        using var toAMissingFile = await ConfirmWithWildcardAsync(intruder, Guid.CreateVersion7());

        toAForeignFile.StatusCode.ShouldBe(toAMissingFile.StatusCode);

        var foreign = await ApiJson.ReadProblemAsync(toAForeignFile, TestToken);
        var missing = await ApiJson.ReadProblemAsync(toAMissingFile, TestToken);

        foreign.BodyWithoutTraceId.ShouldBe(
            missing.BodyWithoutTraceId,
            "these two bodies are what an enumeration attack reads. Any difference between them — a " +
            "code, a detail, a title — turns this endpoint into a way of asking which ids exist.");
    }

    [Fact]
    public async Task AnotherUsersFile_IsAbsentFromTheListing()
    {
        var (owner, _, _) = await SignInAsync("owner");
        var (intruder, _, _) = await SignInAsync("intruder");

        var registered = await RegisterFileAsync(owner);

        using var response = await intruder.GetAsync(new Uri(_filesRoute, UriKind.Relative), TestToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var page = await ApiJson.ReadAsync<PagedResponse<StoredFileResponse>>(response, TestToken);

        page.Items.ShouldNotContain(
            item => item.Id == registered.Id,
            "the listing filters on the owner inside the query, so another caller's row must never " +
            "reach the projection at all.");
    }

    [Fact]
    public async Task TheRegistrationResponse_ForbidsStoringTheGrantItCarries()
    {
        var (client, _, _) = await SignInAsync();

        using var response = await client.PostAsJsonAsync(
            new Uri(_filesRoute, UriKind.Relative),
            ARegistration(),
            TestToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        response.Headers.CacheControl?.NoStore.ShouldBe(
            true,
            "the body holds a signed upload URL. Anything that may store this response stores a " +
            "credential, and the URL outlives the response by the whole grant lifetime.");
    }

    private static RegisterFileRequest ARegistration() =>
        new(
            "document",
            "quarterly-report.pdf",
            "application/pdf",
            SizeInBytes: 4_096,

            new string('a', 64));

    private static async Task<StoredFileRegistrationResponse> RegisterFileAsync(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync(
            new Uri(_filesRoute, UriKind.Relative),
            ARegistration(),
            TestToken);

        if (response.StatusCode != HttpStatusCode.Created)
        {
            throw new InvalidOperationException(
                $"Registering a file failed with {(int)response.StatusCode}: " +
                await response.Content.ReadAsStringAsync(TestToken));
        }

        return await ApiJson.ReadAsync<StoredFileRegistrationResponse>(response, TestToken);
    }

    private static async Task<HttpResponseMessage> ConfirmWithWildcardAsync(HttpClient client, Guid fileId)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            new Uri($"{_filesRoute}/{fileId}/confirm", UriKind.Relative));

        request.Headers.IfMatch.Add(EntityTagHeaderValue.Any);

        return await client.SendAsync(request, TestToken);
    }

    private static async Task<string> GiveTheOwnerAFileAsync(ForeignRecordScene scene) =>
        (await RegisterFileAsync(scene.Owner.Client)).Id.ToString();

    private static async Task<bool> IsStillThereAsync(ForeignRecordScene scene, string fileId)
    {
        using var response = await scene.Owner.Client.GetAsync(
            new Uri($"{_filesRoute}/{fileId}", UriKind.Relative),
            scene.CancellationToken);

        return response.StatusCode == HttpStatusCode.OK;
    }
}
