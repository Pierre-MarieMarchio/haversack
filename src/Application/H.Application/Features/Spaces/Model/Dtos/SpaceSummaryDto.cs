using Haversack.Domain.Features.Spaces.Model.ValueObjects;

namespace Haversack.Application.Features.Spaces.Model.Dtos;

public sealed record SpaceSummaryDto(
    Guid Id,
    string Name,
    SpaceType Type);
