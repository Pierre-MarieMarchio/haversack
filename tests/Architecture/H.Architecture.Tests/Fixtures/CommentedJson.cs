using System.Text.Json;

namespace Haversack.Architecture.Tests.Fixtures;

/// <summary>The JSON the front tools accept in a <c>tsconfig.json</c> or an <c>angular.json</c>.</summary>
internal static class CommentedJson
{
    internal static readonly JsonDocumentOptions Options = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };
}
