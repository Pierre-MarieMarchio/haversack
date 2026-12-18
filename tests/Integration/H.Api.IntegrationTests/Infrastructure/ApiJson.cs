using System.Text.Json;
using System.Text.RegularExpressions;
using Haversack.Presentation.Core.Http.Errors;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Haversack.Api.IntegrationTests.Infrastructure;

public sealed record ProblemResponse(int? Status, string? Title, string? Detail, string? Code, string? Type, string Body)
{
    public string BodyWithoutTraceId => ApiJson.WithoutTraceId(Body);
}

public static class ApiJson
{
    private static readonly JsonSerializerOptions _options = new(JsonSerializerDefaults.Web);

    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    public static string WithoutTraceId(string body) =>
        Regex.Replace(body, "\"traceId\"\\s*:\\s*\"[^\"]*\"", "\"traceId\":\"·\"", RegexOptions.None, _timeout);

    public static async Task<T> ReadAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(response);

        string body = await response.Content.ReadAsStringAsync(cancellationToken);

        try
        {
            return JsonSerializer.Deserialize<T>(body, _options)
                ?? throw new InvalidOperationException($"The body deserialised to null: {body}");
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException(
                $"Could not read a {typeof(T).Name} from a {(int)response.StatusCode} response: {body}",
                exception);
        }
    }

    public static string ProblemTypeFor(IServiceProvider services, string code)
    {
        string baseUri = services.GetRequiredService<IOptions<ProblemTypesOptions>>().Value.BaseUri;

        return $"{baseUri.TrimEnd('/')}/{code}";
    }

    public static async Task<ProblemResponse> ReadProblemAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(response);

        string body = await response.Content.ReadAsStringAsync(cancellationToken);

        using var document = JsonDocument.Parse(body);
        var root = document.RootElement;

        return new ProblemResponse(
            ReadInt32(root, "status"),
            ReadString(root, "title"),
            ReadString(root, "detail"),
            ReadString(root, "code"),
            ReadString(root, "type"),
            body);
    }

    private static string? ReadString(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static int? ReadInt32(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number
            ? value.GetInt32()
            : null;
}
