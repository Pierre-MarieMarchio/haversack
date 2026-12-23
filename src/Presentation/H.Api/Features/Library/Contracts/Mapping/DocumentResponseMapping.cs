using Haversack.Api.Common.Contracts;
using Haversack.Api.Features.Library.Contracts.Responses;
using Haversack.Application.Core.Common.Concurrency;
using Haversack.Application.Core.Common.Results;
using Haversack.Application.Features.Library.Model.Dtos;

namespace Haversack.Api.Features.Library.Contracts.Mapping;

internal static class DocumentResponseMapping
{
    public static Result<Versioned<DocumentResponse>> ToDocumentResponse(Result<Versioned<DocumentDto>> result) =>
        result.Map(value => new Versioned<DocumentResponse>(ToResponse(value.Value), value.Version));

    public static Result<PagedResponse<DocumentSummaryResponse>> ToPageResponse(
        Result<PagedResult<DocumentSummaryDto>> result) =>
        result.Map(value => PagedResponse.From(value, ToSummaryResponse));

    private static DocumentSummaryResponse ToSummaryResponse(DocumentSummaryDto summary) =>
        new(summary.Id, summary.Title, summary.CreatedAt, summary.LastModifiedAt);

    private static DocumentResponse ToResponse(DocumentDto document) =>
        new(document.Id, document.FolderId, document.Title, document.CreatedAt, document.LastModifiedAt);
}
