using Haversack.Application.Core.Common.Concurrency;
using Haversack.Application.Features.Library.Model.Dtos;
using Haversack.Domain.Features.Library.Model.Entities;

namespace Haversack.Application.Features.Library.Model.Mapping;

internal static class DocumentDtoMapping
{
    public static Versioned<DocumentDto> Detail(Document document)
    {
        ArgumentNullException.ThrowIfNull(document);

        var detail = new DocumentDto(
            document.Id.Value,
            document.FolderId.Value,
            document.Title,
            document.CreatedAt,
            document.LastModifiedAt,
            document.ContentFormat,
            [.. document.Blocks.Select(block => new DocumentBlockDto(block.Type, block.Content.Json))]);

        return new Versioned<DocumentDto>(detail, document.Version);
    }
}
