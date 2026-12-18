using System.Net;
using System.Net.Http.Json;
using Haversack.Api.Features.Files.Contracts.Requests;
using Haversack.Api.Features.Files.Contracts.Responses;
using Haversack.Api.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace Haversack.Api.IntegrationTests.Files;

public sealed class StoredFilePreconditionTests(ApiFixture fixture) : IntegrationTestBase(fixture)
{
    private const string _filesRoute = "/api/v1/files";

    [Fact]
    public async Task AWrite_UnderAnEntityTagThisApiNeverIssued_AnswersPreconditionFailed_AndChangesNothing()
    {
        var (owner, _, _) = await SignInAsync("owner");
        var registered = await RegisterFileAsync(owner);
        var file = new Uri($"{_filesRoute}/{registered.Id}", UriKind.Relative);

        using var request = new HttpRequestMessage(HttpMethod.Delete, file);
        request.Headers.TryAddWithoutValidation("If-Match", "\"1\"").ShouldBeTrue();

        using var response = await owner.SendAsync(request, TestToken);

        response.StatusCode.ShouldBe(
            HttpStatusCode.PreconditionFailed,
            "a well-formed tag that names no version of this file is a stale or foreign one: the "
            + "caller has to re-read, which a 500 never tells them.");

        var problem = await ApiJson.ReadProblemAsync(response, TestToken);

        problem.Code.ShouldBe("precondition.failed");

        using var afterwards = await owner.GetAsync(file, TestToken);

        afterwards.StatusCode.ShouldBe(
            HttpStatusCode.OK,
            "a refused precondition has to have refused the delete as well.");
    }

    private static async Task<StoredFileRegistrationResponse> RegisterFileAsync(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync(
            new Uri(_filesRoute, UriKind.Relative),
            new RegisterFileRequest(
                "document",
                "quarterly-report.pdf",
                "application/pdf",
                SizeInBytes: 4_096,
                new string('a', 64)),
            TestToken);

        if (response.StatusCode != HttpStatusCode.Created)
        {
            throw new InvalidOperationException(
                $"Registering a file failed with {(int)response.StatusCode}: " +
                await response.Content.ReadAsStringAsync(TestToken));
        }

        return await ApiJson.ReadAsync<StoredFileRegistrationResponse>(response, TestToken);
    }
}
