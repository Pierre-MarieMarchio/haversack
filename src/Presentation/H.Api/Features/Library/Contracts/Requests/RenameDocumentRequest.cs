using System.Text.Json.Serialization;

namespace Haversack.Api.Features.Library.Contracts.Requests;

/// <summary>What to change in a document: a JSON Merge Patch, in which a member left out stays as it is.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record RenameDocumentRequest
{
    /// <summary>At most 500 characters once trimmed; another document may have it, and <c>null</c> is refused.</summary>
    public string? Title
    {
        get;
        init
        {
            field = value;
            HasTitle = true;
        }
    }

    // A public member is bound even under JsonIgnore, so that the body {"hasTitle":true} would not be refused.
    internal bool HasTitle { get; private init; }
}
