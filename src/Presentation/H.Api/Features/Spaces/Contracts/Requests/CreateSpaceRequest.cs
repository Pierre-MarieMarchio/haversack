namespace Haversack.Api.Features.Spaces.Contracts.Requests;

/// <summary>The space to create, whose owner is the authenticated caller.</summary>
/// <param name="Name">Required, at most 100 characters once trimmed.</param>
/// <param name="Description">Optional, at most 1000 characters once trimmed; blank counts as left out.</param>
/// <param name="GameSystem">Optional, at most 100 characters once trimmed; blank counts as left out.</param>
/// <param name="Type">Required: <c>CAMPAIGN</c> or <c>ONE_SHOT</c>.</param>
public sealed record CreateSpaceRequest(
    string Name,
    string? Description,
    string? GameSystem,
    string Type);
