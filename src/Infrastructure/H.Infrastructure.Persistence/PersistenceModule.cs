using Haversack.Application.Core.Common.Idempotency;
using Haversack.Application.Core.Common.Ports;
using Haversack.Infrastructure.Core;
using Haversack.Infrastructure.Core.Common.Contexts;
using Haversack.Infrastructure.Core.Common.Options;
using Haversack.Infrastructure.Core.Common.Saving;
using Haversack.Infrastructure.Persistence.Common.Contexts;
using Haversack.Infrastructure.Persistence.Common.Idempotency;
using Haversack.Infrastructure.Persistence.Common.Leases;
using Haversack.Infrastructure.Persistence.Features.OrphanedUserData.Adapters.Policies;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Npgsql;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

namespace Haversack.Infrastructure.Persistence;

public static class PersistenceModule
{
    public static IServiceCollection AddPersistenceModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        string connectionString = DefaultConnectionString.Require(configuration);

        AddDatabaseOptions(services, configuration);
        AddSharedServices(services);
        AddOrphanedUserDataFeature(services);
        AddIdempotencyFeature(services, configuration);
        AddContext(services, connectionString);
        AddContextFactory(services);
        AddDatabaseTelemetry(services);

        return services.AddAdapters(typeof(PersistenceModule).Assembly);
    }

    private static void AddDatabaseOptions(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<DatabaseOptions>()
            .Bind(configuration.GetSection(DatabaseOptions.SectionName))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<DatabaseOptions>, DatabaseOptionsValidator>();
    }

    private static void AddSharedServices(IServiceCollection services)
    {
        services.AddSystemClock();

        services.TryAddSingleton<ILeaderLease, LeaderLease>();
        services.TryAddScoped<TransactionLock>();

        services.AddContextUnitOfWork<AppDbContext>();
        services.AddSavingInterceptors();

        services.TryAddScoped<IUnitOfWork>(
            provider => provider.GetRequiredService<IContextUnitOfWork<AppDbContext>>());
    }

    private static void AddOrphanedUserDataFeature(IServiceCollection services) =>
        services.AddScoped<IUserDataErasurePolicy, SharedAuthorErasurePolicy<AppDbContext>>();

    private static void AddIdempotencyFeature(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<IdempotencyPurgeOptions>()
            .Bind(configuration.GetSection(IdempotencyPurgeOptions.SectionName))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<IdempotencyPurgeOptions>, IdempotencyPurgeOptionsValidator>();

        services.TryAddScoped<IIdempotencyStore, IdempotencyStore>();
    }

    private static void AddContext(IServiceCollection services, string connectionString)
    {
        services.AddDbContext<AppDbContext>((serviceProvider, options) =>
        {
            var database = serviceProvider.GetRequiredService<IOptions<DatabaseOptions>>().Value;

            options
                .UseAggregateFlushing(serviceProvider)
                .UseAuditStamping(serviceProvider)
                .UseDomainEventDispatch(serviceProvider)
                .UseDatabase(connectionString, database, AppDbContext.Migrations);
        });
    }

    private static void AddContextFactory(IServiceCollection services) => services.AddDbContextFactory<AppDbContext>(lifetime: ServiceLifetime.Scoped);

    private static void AddDatabaseTelemetry(IServiceCollection services)
    {
        services.ConfigureOpenTelemetryTracerProvider((_, tracing) => tracing.AddNpgsql());

        services.ConfigureOpenTelemetryMeterProvider((_, metrics) => metrics.AddMeter("Npgsql"));
    }
}
