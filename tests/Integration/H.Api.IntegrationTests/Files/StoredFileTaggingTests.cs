using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Haversack.Api.Features.Files.Contracts.Requests;
using Haversack.Api.Features.Files.Contracts.Responses;
using Haversack.Api.IntegrationTests.Infrastructure;
using Haversack.Domain.Features.Files.Model.Entities;
using Shouldly;
using Xunit;

namespace Haversack.Api.IntegrationTests.Files;

public sealed class StoredFileTaggingTests(ApiFixture fixture) : IntegrationTestBase(fixture)
{
    private const string _filesRoute = "/api/v1/files";

    [Fact]
    public async Task TagsSurviveTheRoundTrip_NormalisedAndDeDuplicated()
    {
        var (owner, _, _) = await SignInAsync("owner");
        var registered = await RegisterFileAsync(owner);
        var file = new Uri($"{_filesRoute}/{registered.Id}", UriKind.Relative);

        using var written = await ReplaceTagsAsync(
            owner,
            file,
            await ReadVersionAsync(owner, file),
            ["Invoice", "invoice ", "2026"]);

        written.StatusCode.ShouldBe(HttpStatusCode.OK);

        var afterWriting = await written.Content.ReadFromJsonAsync<StoredFileResponse>(TestToken);

        afterWriting.ShouldNotBeNull().Tags.ShouldBe(["invoice", "2026"], ignoreOrder: true);

        using var reread = await owner.GetAsync(file, TestToken);

        var afterReading = await reread.Content.ReadFromJsonAsync<StoredFileResponse>(TestToken);

        afterReading.ShouldNotBeNull().Tags.ShouldBe(["invoice", "2026"], ignoreOrder: true);
    }

    [Fact]
    public async Task ReplacingIsTotal_AndAnEmptySetClearsThem()
    {
        var (owner, _, _) = await SignInAsync("owner");
        var registered = await RegisterFileAsync(owner);
        var file = new Uri($"{_filesRoute}/{registered.Id}", UriKind.Relative);

        using (var first = await ReplaceTagsAsync(owner, file, await ReadVersionAsync(owner, file), ["keep", "drop"]))
        {
            first.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        using (var second = await ReplaceTagsAsync(owner, file, await ReadVersionAsync(owner, file), ["keep", "added"]))
        {
            second.StatusCode.ShouldBe(
                HttpStatusCode.OK,
                await second.Content.ReadAsStringAsync(TestToken));

            var replaced = await second.Content.ReadFromJsonAsync<StoredFileResponse>(TestToken);

            replaced.ShouldNotBeNull().Tags.ShouldBe(
                ["keep", "added"],
                ignoreOrder: true,
                "a replacement is total: what the caller left out is gone, and the row it had in the "
                + "tag table with it.");
        }

        using var cleared = await ReplaceTagsAsync(owner, file, await ReadVersionAsync(owner, file), []);

        cleared.StatusCode.ShouldBe(
            HttpStatusCode.OK,
            await cleared.Content.ReadAsStringAsync(TestToken));

        var afterClearing = await cleared.Content.ReadFromJsonAsync<StoredFileResponse>(TestToken);

        afterClearing.ShouldNotBeNull().Tags.ShouldBeEmpty(
            "an empty list is how a caller asks for no tags, which is why the field is required and "
            + "an empty value is not a validation failure.");
    }

    [Fact]
    public async Task DeletingTheOnlyFileThatCarriesATag_TakesItOffTheUsedTags()
    {
        var (owner, _, _) = await SignInAsync("owner");
        var registered = await RegisterFileAsync(owner);
        var file = new Uri($"{_filesRoute}/{registered.Id}", UriKind.Relative);
        var usedTags = new Uri($"{_filesRoute}/tags", UriKind.Relative);

        using (var tagged = await ReplaceTagsAsync(owner, file, await ReadVersionAsync(owner, file), ["invoice"]))
        {
            tagged.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        var before = await owner.GetFromJsonAsync<UsedTagsResponse>(usedTags, TestToken);

        before.ShouldNotBeNull().Tags.ShouldBe(
            ["invoice"],
            "the list has to be read, and so cached, before the delete, or the read below proves "
            + "nothing about the cache.");

        using (var delete = new HttpRequestMessage(HttpMethod.Delete, file))
        {
            delete.Headers.IfMatch.Add(await ReadVersionAsync(owner, file));

            using var deleted = await owner.SendAsync(delete, TestToken);

            deleted.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        var after = await owner.GetFromJsonAsync<UsedTagsResponse>(usedTags, TestToken);

        after.ShouldNotBeNull().Tags.ShouldBeEmpty(
            "no file carries the tag any more, so suggesting it offers a filter that finds nothing.");
    }

    [Fact]
    public async Task MoreTagsThanTheFileWillCarry_IsRefused()
    {
        var (owner, _, _) = await SignInAsync("owner");
        var registered = await RegisterFileAsync(owner);

        string[] tooMany = [.. Enumerable
            .Range(0, StoredFile.MaxTags + 1)
            .Select(index => $"tag-{index}")];

        var file = new Uri($"{_filesRoute}/{registered.Id}", UriKind.Relative);

        using var response = await ReplaceTagsAsync(owner, file, await ReadVersionAsync(owner, file), tooMany);

        response.StatusCode.ShouldBe(
            HttpStatusCode.BadRequest,
            "the cap is read from the aggregate by the validator, so a set over it is refused before "
            + "the domain has to raise for it.");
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
        using var request = new HttpRequestMessage(HttpMethod.Put, new Uri($"{file}/tags", UriKind.Relative));
        request.Headers.IfMatch.Add(version);
        request.Content = JsonContent.Create(new ReplaceStoredFileTagsRequest(tags));

        return await client.SendAsync(request, TestToken);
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
