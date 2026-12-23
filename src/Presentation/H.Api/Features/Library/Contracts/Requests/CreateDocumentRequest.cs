namespace Haversack.Api.Features.Library.Contracts.Requests;

/// <summary>The document to create in a space.</summary>
/// <param name="Title">Required, at most 500 characters once trimmed; another document may have it.</param>
/// <param name="FolderId">A folder of the space; left out, the document goes to the unsorted one.</param>
public sealed record CreateDocumentRequest(
    string Title,
    Guid? FolderId);
