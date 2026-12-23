namespace Haversack.Api.Features.Search.Contracts.Requests;

/// <summary>What to look for in the titles of a space.</summary>
/// <param name="Text">Required, at most 100 characters once trimmed; none of them is a wildcard.</param>
public sealed record SearchRequest(string Text);
