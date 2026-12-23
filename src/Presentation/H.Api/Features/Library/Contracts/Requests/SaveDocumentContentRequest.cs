using System.Text.Json.Serialization;

namespace Haversack.Api.Features.Library.Contracts.Requests;

/// <summary>The whole content of a document, which replaces the stored one.</summary>
/// <param name="ContentFormat">The format the blocks are written in: <c>1</c>, the only one.</param>
/// <param name="Blocks">At most 1,000, in their order; an empty list empties the document.</param>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record SaveDocumentContentRequest(
    [property: JsonRequired] int ContentFormat,
    IReadOnlyList<DocumentBlockRequest> Blocks);
