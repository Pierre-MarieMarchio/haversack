using Haversack.Api.Features.Library.Contracts.Responses;
using Haversack.Application.Core.Common.Concurrency;
using Haversack.Application.Core.Common.Results;
using Haversack.Application.Features.Library.Model.Dtos;

namespace Haversack.Api.Features.Library.Contracts.Mapping;

internal static class DocumentResponseMapping
{
    public static Result<Versioned<DocumentResponse>> ToDocumentResponse(Result<Versioned<DocumentDto>> result) =>
        result.Map(value => new Versioned<DocumentResponse>(ToResponse(value.Value), value.Version));

    private static DocumentResponse ToResponse(DocumentDto document) =>
        new(document.Id, document.FolderId, document.Title, document.CreatedAt, document.LastModifiedAt);
}
