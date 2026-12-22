using System.Net.Http.Headers;
using System.Net.Http.Json;
using Haversack.Api.Features.Files.Contracts.Requests;
using Shouldly;

namespace Haversack.Api.IntegrationTests.Files;

internal static class StoredFileTestSupport
{
    public static async Task<EntityTagHeaderValue> ReadVersionAsync(
        HttpClient client,
        Uri file,
        CancellationToken cancellationToken)
    {
        using var response = await client.GetAsync(file, cancellationToken);

        return response.Headers.ETag.ShouldNotBeNull();
    }

    public static async Task<HttpResponseMessage> ReplaceTagsAsync(
        HttpClient client,
        Uri file,
        EntityTagHeaderValue version,
        string[] tags,
        CancellationToken cancellationToken)
    {
        using var request = ATagReplacement(file, tags);
        request.Headers.IfMatch.Add(version);

        return await client.SendAsync(request, cancellationToken);
    }

    public static HttpRequestMessage ATagReplacement(Uri file, string[] tags) =>
        new(HttpMethod.Put, new Uri($"{file}/tags", UriKind.Relative))
        {
            Content = JsonContent.Create(new ReplaceStoredFileTagsRequest(tags)),
        };
}
