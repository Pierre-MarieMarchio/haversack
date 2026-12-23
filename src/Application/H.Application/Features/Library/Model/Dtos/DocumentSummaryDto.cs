namespace Haversack.Application.Features.Library.Model.Dtos;

public sealed record DocumentSummaryDto(
    Guid Id,
    string Title,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LastModifiedAt);
