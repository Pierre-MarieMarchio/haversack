namespace Haversack.Application.Features.Library.Model.Dtos;

public sealed record DocumentDto(
    Guid Id,
    Guid FolderId,
    string Title,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LastModifiedAt,
    int ContentFormat,
    IReadOnlyList<DocumentBlockDto> Blocks);
