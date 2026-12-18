namespace Haversack.Api.IntegrationTests.Infrastructure;

/// <summary>
/// A test class of a feature whose routes name a record that belongs to one account: it says, route by route, how
/// to give such a record to an owner, so that <c>ForeignRecordTests</c> can aim another account at it.
/// </summary>
public interface IDeclaresForeignRecords
{
    static abstract IEnumerable<ForeignRecord> ForeignRecords { get; }
}
