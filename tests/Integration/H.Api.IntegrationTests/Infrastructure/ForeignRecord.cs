namespace Haversack.Api.IntegrationTests.Infrastructure;

/// <summary>How one route meets a record of another account.</summary>
/// <param name="Route">The route as the endpoint data source names it: the method, a space, then the raw template.</param>
/// <param name="SeedAsync">
/// Gives the owner a record of their own, and answers its id as the route spells it: one segment for each parameter of
/// the route, in its order, separated by <c>/</c>.
/// </param>
/// <param name="IsStillThereAsync">Whether the owner still has the record after the intruder's two calls.</param>
public sealed record ForeignRecord(
    string Route,
    Func<ForeignRecordScene, Task<string>> SeedAsync,
    Func<ForeignRecordScene, string, Task<bool>> IsStillThereAsync)
{
    /// <summary>A valid body for the intruder's call, so that validation never answers before the lookup does.</summary>
    public Func<ForeignRecordScene, HttpContent?> Body { get; init; } = _ => null;

    /// <summary>An id of the same form that names no record, as the route spells it.</summary>
    public Func<string> AbsentId { get; init; } = () => Guid.CreateVersion7().ToString();
}
