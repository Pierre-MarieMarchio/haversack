using Haversack.Api.IntegrationTests.Infrastructure;
using Haversack.Infrastructure.Persistence.Common.Contexts;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Shouldly;
using Xunit;

namespace Haversack.Api.IntegrationTests.Features.Library;

public sealed class SearchTitleMigrationTests : IAsyncLifetime
{
    private const string _before = "AddDocuments";

    private const string _added = "AddSearchTitle";

    // Compose initialises the database with --locale=C, which lowers ASCII letters only; the test server does not.
    private const string _byteOrderDatabase = "byte_order";

    private const string _columnsNamedSearchTitle =
        """
        SELECT COUNT(*) FROM information_schema.columns
        WHERE table_schema = 'library' AND table_name = 'Documents' AND column_name = 'SearchTitle'
        """;

    private const string _functionsNamedSimplifyTitle =
        """
        SELECT COUNT(*) FROM information_schema.routines
        WHERE routine_schema = 'library' AND routine_name = 'simplify_title'
        """;

    private readonly DatabaseServer _server = new("haversack_migration_tests");

    private ServiceProvider? _host;

    private static CancellationToken TestToken => TestContext.Current.CancellationToken;

    private ServiceProvider Host => _host ?? throw new InvalidOperationException("The host has not been created.");

    private TestDatabase Database => new(Host);

    public async ValueTask InitializeAsync()
    {
        await _server.StartAsync(TestToken);

        await using (var server = CreateHost(_server.ConnectionString))
        {
            await new TestDatabase(server).ExecuteAsync(
                $"CREATE DATABASE {_byteOrderDatabase} LOCALE 'C' TEMPLATE template0",
                TestToken);
        }

        _host = CreateHost(
            new NpgsqlConnectionStringBuilder(_server.ConnectionString) { Database = _byteOrderDatabase }.ConnectionString);

        await MigrateToAsync(_before);
        await CreateADocumentAsync();
    }

    public async ValueTask DisposeAsync()
    {
        if (_host is not null)
        {
            await _host.DisposeAsync();
        }

        await _server.DisposeAsync();
    }

    [Fact]
    public async Task ADocumentCreatedBeforeTheSearchTitle_GetsIt_AndKeepsItsTitleAndLastChange()
    {
        var before = await ReadDocumentAsync();

        await MigrateToAsync(_added);

        (await Database.QueryAsync("""SELECT "SearchTitle" FROM library."Documents" """, TestToken))
            .ShouldBe(["foret des coeurs"]);
        (await ReadDocumentAsync()).ShouldBe(before);
    }

    [Fact]
    public async Task ACapitalLetter_IsLowered_WhateverTheCollationOfTheDatabase()
    {
        await MigrateToAsync(_added);

        (await Database.QueryAsync("SELECT library.simplify_title('CŒUR ÆTHER ØRE ŁÓDŹ ΣΩ')", TestToken))
            .ShouldBe(["coeur aether ore lodz σω"]);
    }

    [Fact]
    public async Task GoingBack_RemovesTheColumnAndItsFunction_AndKeepsTheDocument()
    {
        var before = await ReadDocumentAsync();
        await MigrateToAsync(_added);
        (await Database.CountAsync(_columnsNamedSearchTitle, TestToken)).ShouldBe(1);
        (await Database.CountAsync(_functionsNamedSimplifyTitle, TestToken)).ShouldBe(1);

        await MigrateToAsync(_before);

        (await Database.CountAsync(_columnsNamedSearchTitle, TestToken)).ShouldBe(0);
        (await Database.CountAsync(_functionsNamedSimplifyTitle, TestToken)).ShouldBe(0);
        (await ReadDocumentAsync()).ShouldBe(before);
    }

    private static ServiceProvider CreateHost(string connectionString) =>
        PersistenceHost.Create(new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["ConnectionStrings:Default"] = connectionString,
        });

    private async Task MigrateToAsync(string migration)
    {
        await using var scope = Host.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<AppDbContext>()
            .GetService<IMigrator>()
            .MigrateAsync(migration, TestToken);
    }

    private Task CreateADocumentAsync() =>
        Database.ExecuteAsync(
            """
            INSERT INTO library."Folders" ("Id", "SpaceId", "Name", "CreatedAt")
            VALUES ('01941f29-7c00-7000-8000-000000000001', '01941f29-7c00-7000-8000-000000000002', 'Lieux', '2026-12-01T10:00:00Z');

            INSERT INTO library."Documents" ("Id", "SpaceId", "FolderId", "Title", "Visibility", "CreatedAt", "LastModifiedAt")
            VALUES ('01941f29-7c00-7000-8000-000000000003', '01941f29-7c00-7000-8000-000000000002',
                '01941f29-7c00-7000-8000-000000000001', 'Forêt des Cœurs', 'GM_ONLY', '2026-12-01T10:00:00Z', '2026-12-02T11:30:00Z');
            """,
            TestToken);

    private Task<IReadOnlyList<string>> ReadDocumentAsync() =>
        Database.QueryAsync("""SELECT concat_ws('|', "Title", "LastChangedAt") FROM library."Documents" """, TestToken);
}
