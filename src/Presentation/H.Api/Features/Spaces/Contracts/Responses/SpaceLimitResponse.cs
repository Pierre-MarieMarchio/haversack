namespace Haversack.Api.Features.Spaces.Contracts.Responses;

/// <summary>How many active spaces the caller has, and how many the account may keep.</summary>
/// <param name="Active">The caller's active spaces, which can exceed the limit.</param>
/// <param name="Limit">The most active spaces an account may keep.</param>
public sealed record SpaceLimitResponse(int Active, int Limit);
