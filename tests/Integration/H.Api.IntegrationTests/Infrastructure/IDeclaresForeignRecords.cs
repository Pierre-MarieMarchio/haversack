namespace Haversack.Api.IntegrationTests.Infrastructure;

/// <summary>
/// A test class of a feature whose routes name a record: it declares each such route, either with the way to give
/// an owner a record that another account then aims at, or as reaching another account's record by design, so that
/// <c>ForeignRecordTests</c> knows every one of them.
/// </summary>
public interface IDeclaresForeignRecords
{
    static virtual IEnumerable<ForeignRecord> ForeignRecords => [];

    /// <summary>The routes, named as <see cref="ForeignRecord.Route"/> names them, that may reach any account's record.</summary>
    static virtual IEnumerable<string> RoutesOpenAcrossAccounts => [];
}
