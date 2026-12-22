namespace Haversack.Api.Features.Spaces.Contracts.Responses;

/// <summary>The wire shape of one space, whose version travels in the <c>ETag</c> header.</summary>
public sealed record SpaceResponse(
    Guid Id,
    string Name,
    string? Description,
    string? GameSystem,
    string Type,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LastModifiedAt);
