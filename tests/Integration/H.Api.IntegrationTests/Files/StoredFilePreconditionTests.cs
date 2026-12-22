using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Haversack.Api.Features.Files.Contracts.Requests;
using Haversack.Api.Features.Files.Contracts.Responses;
using Haversack.Api.IntegrationTests.Infrastructure;
using Haversack.Infrastructure.InMemory.Features.Files;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace Haversack.Api.IntegrationTests.Files;

public sealed class StoredFilePreconditionTests(ApiFixture fixture) : IntegrationTestBase(fixture)
{
    private const string _filesRoute = "/api/v1/files";

    private static readonly byte[] _content = "%PDF-1.7 quarterly report"u8.ToArray();

    public enum FileWrite
    {
        Confirm,
        Delete,
        ReplaceTags,
    }

    public static TheoryData<FileWrite> EveryFileWrite => new()
    {
        FileWrite.Confirm,
        FileWrite.Delete,
        FileWrite.ReplaceTags,
    };

    [Theory]
    [MemberData(nameof(EveryFileWrite))]
    public async Task AWrite_WithoutIfMatch_AnswersPreconditionRequired_AndChangesNothing(FileWrite write)
    {
        var (owner, _, _) = await SignInAsync("owner");
        var file = await GiveADepositedFileAsync(owner);
        var version = await ReadVersionAsync(owner, file);
        string before = await owner.GetStringAsync(file, TestToken);

        using var request = ARequestFor(write, file);

        using var response = await owner.SendAsync(request, TestToken);

        response.StatusCode.ShouldBe(
            HttpStatusCode.PreconditionRequired,
            "a caller who names no version would overwrite whatever is stored.");

        (await ApiJson.ReadProblemAsync(response, TestToken)).Code.ShouldBe("precondition.required");

        (await owner.GetStringAsync(file, TestToken)).ShouldBe(before);
        (await ReadVersionAsync(owner, file)).ShouldBe(version);
    }

    [Theory]
    [MemberData(nameof(EveryFileWrite))]
    public async Task AWrite_UnderAVersionSinceReplaced_AnswersPreconditionFailed_AndChangesNothing(FileWrite write)
    {
        var (owner, _, _) = await SignInAsync("owner");
        var file = await GiveADepositedFileAsync(owner);
        var replaced = await ReadVersionAsync(owner, file);

        using var moved = await ReplaceTagsAsync(owner, file, replaced, ["moved"]);

        moved.StatusCode.ShouldBe(HttpStatusCode.OK);

        var version = await ReadVersionAsync(owner, file);
        string before = await owner.GetStringAsync(file, TestToken);

        using var request = ARequestFor(write, file);
        request.Headers.IfMatch.Add(replaced);

        using var response = await owner.SendAsync(request, TestToken);

        response.StatusCode.ShouldBe(HttpStatusCode.PreconditionFailed);

        (await ApiJson.ReadProblemAsync(response, TestToken)).Code.ShouldBe("precondition.failed");

        (await owner.GetStringAsync(file, TestToken)).ShouldBe(before);
        (await ReadVersionAsync(owner, file)).ShouldBe(version);
    }

    [Theory]
    [MemberData(nameof(EveryFileWrite))]
    public async Task AWrite_UnderTheCurrentVersion_Passes(FileWrite write)
    {
        var (owner, _, _) = await SignInAsync("owner");
        var file = await GiveADepositedFileAsync(owner);

        using var request = ARequestFor(write, file);
        request.Headers.IfMatch.Add(await ReadVersionAsync(owner, file));

        using var response = await owner.SendAsync(request, TestToken);

        response.StatusCode.ShouldBe(SuccessOf(write), await response.Content.ReadAsStringAsync(TestToken));
    }

    [Theory]
    [MemberData(nameof(EveryFileWrite))]
    public async Task AWrite_UnderAWildcard_Passes(FileWrite write)
    {
        var (owner, _, _) = await SignInAsync("owner");
        var file = await GiveADepositedFileAsync(owner);

        using var request = ARequestFor(write, file);
        request.Headers.IfMatch.Add(EntityTagHeaderValue.Any);

        using var response = await owner.SendAsync(request, TestToken);

        response.StatusCode.ShouldBe(SuccessOf(write), await response.Content.ReadAsStringAsync(TestToken));
    }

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

    [Theory]
    [InlineData(new[] { "keep" }, new[] { "keep", "added" }, new[] { "other" })]
    [InlineData(new[] { "keep", "drop" }, new[] { "keep" }, new[] { "other" })]
    public async Task ASecondTagReplacement_UnderTheSameVersion_AnswersPreconditionFailed_AndKeepsTheFirstTags(
        string[] before,
        string[] first,
        string[] second)
    {
        var (owner, _, _) = await SignInAsync("owner");
        var registered = await RegisterFileAsync(owner);
        var file = new Uri($"{_filesRoute}/{registered.Id}", UriKind.Relative);

        using var seeded = await ReplaceTagsAsync(owner, file, await ReadVersionAsync(owner, file), before);

        seeded.StatusCode.ShouldBe(HttpStatusCode.OK);

        var version = await ReadVersionAsync(owner, file);

        using var passed = await ReplaceTagsAsync(owner, file, version, first);

        passed.StatusCode.ShouldBe(HttpStatusCode.OK);

        using var refused = await ReplaceTagsAsync(owner, file, version, second);

        refused.StatusCode.ShouldBe(
            HttpStatusCode.PreconditionFailed,
            "the version the second caller read no longer names these tags.");

        var problem = await ApiJson.ReadProblemAsync(refused, TestToken);

        problem.Code.ShouldBe("precondition.failed");

        var afterwards = await owner.GetFromJsonAsync<StoredFileResponse>(file, TestToken);

        afterwards.ShouldNotBeNull().Tags.ShouldBe(first, ignoreOrder: true);
    }

    [Fact]
    public async Task ReplacingTagsWithTheSameOnes_KeepsTheEntityTag()
    {
        var (owner, _, _) = await SignInAsync("owner");
        var registered = await RegisterFileAsync(owner);
        var file = new Uri($"{_filesRoute}/{registered.Id}", UriKind.Relative);

        using var seeded = await ReplaceTagsAsync(owner, file, await ReadVersionAsync(owner, file), ["keep"]);

        seeded.StatusCode.ShouldBe(HttpStatusCode.OK);

        var version = await ReadVersionAsync(owner, file);

        using var repeated = await ReplaceTagsAsync(owner, file, version, ["keep"]);

        repeated.StatusCode.ShouldBe(HttpStatusCode.OK);

        (await ReadVersionAsync(owner, file)).ShouldBe(
            version,
            "nothing changed, so a caller who read before the replacement has nothing to re-read.");
    }

    private static async Task<EntityTagHeaderValue> ReadVersionAsync(HttpClient client, Uri file)
    {
        using var response = await client.GetAsync(file, TestToken);

        return response.Headers.ETag.ShouldNotBeNull();
    }

    private static async Task<HttpResponseMessage> ReplaceTagsAsync(
        HttpClient client,
        Uri file,
        EntityTagHeaderValue version,
        string[] tags)
    {
        using var request = ATagReplacement(file, tags);
        request.Headers.IfMatch.Add(version);

        return await client.SendAsync(request, TestToken);
    }

    private static HttpRequestMessage ARequestFor(FileWrite write, Uri file) => write switch
    {
        FileWrite.Confirm => new(HttpMethod.Post, new Uri($"{file}/confirm", UriKind.Relative)),
        FileWrite.Delete => new(HttpMethod.Delete, file),
        FileWrite.ReplaceTags => ATagReplacement(file, ["written"]),
        _ => throw new ArgumentOutOfRangeException(nameof(write), write, message: null),
    };

    private static HttpRequestMessage ATagReplacement(Uri file, string[] tags) =>
        new(HttpMethod.Put, new Uri($"{file}/tags", UriKind.Relative))
        {
            Content = JsonContent.Create(new ReplaceStoredFileTagsRequest(tags)),
        };

    private static HttpStatusCode SuccessOf(FileWrite write) =>
        write == FileWrite.Delete ? HttpStatusCode.NoContent : HttpStatusCode.OK;

    private async Task<Uri> GiveADepositedFileAsync(HttpClient client)
    {
        var registered = await RegisterFileAsync(client);
        string objectKey = Uri.UnescapeDataString(new Uri(registered.Upload.Url).AbsolutePath.TrimStart('/'));

        Fixture.Factory.Services.GetRequiredService<StoredObjects>()
            .Deposit(objectKey, "application/pdf", _content);

        return new Uri($"{_filesRoute}/{registered.Id}", UriKind.Relative);
    }

    private static async Task<StoredFileRegistrationResponse> RegisterFileAsync(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync(
            new Uri(_filesRoute, UriKind.Relative),
            new RegisterFileRequest(
                "document",
                "quarterly-report.pdf",
                "application/pdf",
                _content.Length,
                Convert.ToHexStringLower(SHA256.HashData(_content))),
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
