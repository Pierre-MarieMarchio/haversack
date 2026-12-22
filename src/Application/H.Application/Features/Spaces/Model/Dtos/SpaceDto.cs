using Haversack.Domain.Features.Spaces.Model.ValueObjects;

namespace Haversack.Application.Features.Spaces.Model.Dtos;

public sealed record SpaceDto(
    Guid Id,
    string Name,
    string? Description,
    string? GameSystem,
    SpaceType Type,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LastModifiedAt);
