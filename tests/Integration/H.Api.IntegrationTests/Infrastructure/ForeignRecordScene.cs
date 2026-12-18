namespace Haversack.Api.IntegrationTests.Infrastructure;

/// <summary>Two signed-in accounts: one owns a record, the other aims at it.</summary>
public sealed record ForeignRecordScene(
    ApiFixture Fixture,
    (HttpClient Client, TestUser User, TestSession Session) Owner,
    (HttpClient Client, TestUser User, TestSession Session) Intruder,
    CancellationToken CancellationToken);
