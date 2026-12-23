using System.Globalization;
using System.Security.Claims;
using System.Text.RegularExpressions;
using Haversack.Api.Common.Security;
using Haversack.Application;
using Haversack.Infrastructure.Auth;
using Haversack.Infrastructure.Auth.Common.Contexts;
using Haversack.Infrastructure.Core.Common.Contexts;
using Haversack.Infrastructure.Persistence;
using Haversack.Infrastructure.Persistence.Common.Contexts;
using Haversack.Presentation.Core.Common.Jobs;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Haversack.Api.UnitTests.Composition;

internal sealed partial class SqliteSavingHost : IAsyncDisposable
{
    private readonly SqliteConnection _businessKeeper;
    private readonly SqliteConnection _authKeeper;
    private readonly HttpContextAccessor _httpContextAccessor;

    private SqliteSavingHost(
        SqliteConnection businessKeeper,
        SqliteConnection authKeeper,
        HttpContextAccessor httpContextAccessor,
        ServiceProvider services,
        PublishedEvents published)
    {
        _businessKeeper = businessKeeper;
        _authKeeper = authKeeper;
        _httpContextAccessor = httpContextAccessor;
        Services = services;
        Published = published;
    }

    public ServiceProvider Services { get; }

    public PublishedEvents Published { get; }

    public static async Task<SqliteSavingHost> StartAsync(CancellationToken cancellationToken)
    {
        string businessDatabase = AnInMemoryDatabase("business");
        string authDatabase = AnInMemoryDatabase("auth");

        var businessKeeper = new SqliteConnection(businessDatabase);
        var authKeeper = new SqliteConnection(authDatabase);
        await businessKeeper.OpenAsync(cancellationToken);
        await authKeeper.OpenAsync(cancellationToken);

        var httpContextAccessor = new HttpContextAccessor();
        var published = new PublishedEvents(businessDatabase);

        var services = new ServiceCollection();
        services.AddLogging();

        services.AddSingleton<IHttpContextAccessor>(httpContextAccessor);
        services.AddApiCallerIdentity();

        services.AddApplicationModule(Configuration());
        services.AddPersistenceModule(Configuration());
        services.AddAccountsCore(Configuration());
        services.AddSessionTokens(Configuration());

        services.AddSingleton(published);

        OnSqlite<AppDbContext>(services, businessDatabase);
        OnSqlite<AuthDbContext>(services, authDatabase);

        var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        var host = new SqliteSavingHost(businessKeeper, authKeeper, httpContextAccessor, provider, published);

        await host.CreateSchemaAsync<AppDbContext>(businessKeeper, cancellationToken);
        await host.CreateSchemaAsync<AuthDbContext>(authKeeper, cancellationToken);

        return host;
    }

    private string BusinessTableOf(string recordTypeName)
    {
        using var scope = Services.CreateScope();
        var model = scope.ServiceProvider.GetRequiredService<AppDbContext>().Model;

        return model.GetEntityTypes().Single(entityType => entityType.ClrType.Name == recordTypeName).GetTableName()!;
    }

    public AsyncServiceScope RequestScope(Guid? userId = null)
    {
        var context = new DefaultHttpContext();

        if (userId is { } id)
        {
            context.User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, id.ToString())],
                authenticationType: "Test"));
        }

        _httpContextAccessor.HttpContext = context;

        return Services.CreateAsyncScope();
    }

    public AsyncServiceScope BackgroundScope() =>
        Services.GetRequiredService<IServiceScopeFactory>().CreateBackgroundScope();

    public Task<int> ExecuteOnBusinessStoreAsync(string sql, CancellationToken cancellationToken) =>
        Published.ExecuteAsync(sql, cancellationToken);

    public async ValueTask DisposeAsync()
    {
        _httpContextAccessor.HttpContext = null;
        await Services.DisposeAsync();
        await _businessKeeper.DisposeAsync();
        await _authKeeper.DisposeAsync();
    }

    internal static string AnInMemoryDatabase(string name) =>
        new SqliteConnectionStringBuilder
        {
            DataSource = string.Create(CultureInfo.InvariantCulture, $"{name}-{Guid.NewGuid():N}"),
            Mode = SqliteOpenMode.Memory,
            Cache = SqliteCacheMode.Shared,
        }.ToString();

    internal static void OnSqlite<TContext>(IServiceCollection services, string connectionString)
        where TContext : DbContext
    {
        var composed = services.Single(
            descriptor => descriptor.ServiceType == typeof(DbContextOptions<TContext>));
        var compose = composed.ImplementationFactory
            ?? throw new InvalidOperationException(
                $"The options for {typeof(TContext).Name} are no longer registered as a factory.");

        services.Remove(composed);
        services.Add(new ServiceDescriptor(
            typeof(DbContextOptions<TContext>),
            provider =>
            {
                var options = (DbContextOptions<TContext>)compose(provider);
                var withoutProvider = options.Extensions
                    .Where(extension => extension is not RelationalOptionsExtension)
                    .ToDictionary(extension => extension.GetType());

                return new DbContextOptionsBuilder<TContext>(new DbContextOptions<TContext>(withoutProvider))
                    .UseSqlite(connectionString)
                    .Options;
            },
            composed.Lifetime));
    }

    private Task CreateSchemaAsync<TContext>(
        SqliteConnection connection,
        CancellationToken cancellationToken)
        where TContext : DbContext =>
        CreateSchemaAsync<TContext>(Services, connection, cancellationToken);

    internal static async Task CreateSchemaAsync<TContext>(
        IServiceProvider services,
        SqliteConnection connection,
        CancellationToken cancellationToken)
        where TContext : DbContext
    {
        await using var scope = services.CreateAsyncScope();
        string script = scope.ServiceProvider.GetRequiredService<TContext>().Database.GenerateCreateScript();

        await using var command = connection.CreateCommand();
        // SQLite has neither xmin nor the functions the migrations create in PostgreSQL.
        command.CommandText = XminColumn()
            .Replace(script, "\"xmin\" INTEGER NOT NULL DEFAULT 1")
            .Replace("library.simplify_title(\"Title\")", "lower(\"Title\")", StringComparison.Ordinal);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static IConfiguration Configuration() =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>(StringComparer.Ordinal)
            {
                ["ConnectionStrings:Default"] = DatabaseProvider.DesignTimeConnectionString,
            })
            .Build();

    [GeneratedRegex("\"xmin\" xid NOT NULL")]
    private static partial Regex XminColumn();

}
