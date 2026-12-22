namespace Haversack.Api.Features.Spaces.Contracts.Responses;

/// <summary>The wire shape of one space inside a page: no more than a player may read of it.</summary>
public sealed record SpaceSummaryResponse(
    Guid Id,
    string Name,
    string Type);
