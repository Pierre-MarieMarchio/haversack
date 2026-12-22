namespace Haversack.Domain.Features.Spaces.Model.Entities;

public sealed record SpaceContent(
    string Name,
    string? Description,
    string? GameSystem);
