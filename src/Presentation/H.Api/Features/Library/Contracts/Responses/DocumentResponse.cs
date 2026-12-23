namespace Haversack.Api.Features.Library.Contracts.Responses;

/// <summary>The wire shape of one document, whose version travels in the <c>ETag</c> header.</summary>
public sealed record DocumentResponse(
    Guid Id,
    Guid FolderId,
    string Title,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LastModifiedAt,
    int ContentFormat,
    IReadOnlyList<DocumentBlockResponse> Blocks);
