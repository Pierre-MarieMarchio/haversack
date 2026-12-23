using System.Data;
using System.Data.Common;
using Haversack.Api.IntegrationTests.Infrastructure;
using Haversack.Application.Core.Common.Ports;
using Haversack.Application.Features.Files.Ports.OwnerQuotaLock;
using Haversack.Domain.Core.Common.Primitives;
using Haversack.Domain.Features.Files.Model.ValueObjects;
using Haversack.Domain.Features.Spaces.Model.Entities;
using Haversack.Domain.Features.Spaces.Model.ValueObjects;
using Haversack.Domain.Features.Spaces.Repositories;
using Haversack.Infrastructure.Persistence.Common.Contexts;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace Haversack.Api.IntegrationTests.Features.Spaces;

public sealed class EventsOfAnExplicitTransactionTests(ApiFixture fixture) : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task AConsumer_GetsAConnection_WhenTheTransactionHeldTheOnlyOneOfThePool()
    {
        var connectionString = new DbConnectionStringBuilder { ConnectionString = Fixture.ConnectionString };
        connectionString["Timeout"] = "3";
        await using var host = Fixture.Factory.WithWebHostBuilder(builder => builder
            .UseSetting("ConnectionStrings:Default", connectionString.ConnectionString)
            .UseSetting("Database:MaxPoolSize", "1"));
        await using var scope = host.Services.CreateAsyncScope();

        var space = await CreateSpaceUnderATransactionAsync(scope.ServiceProvider);

        (await CountFoldersOfAsync(space)).ShouldBe(5);
    }

    [Fact]
    public async Task AConsumer_RetriesATransientFault_WhenAnExecutionStrategyRunsTheTransaction()
    {
        var fault = new FirstFolderInsertFault();
        await using var host = Fixture.Factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(
            services => services.ConfigureDbContext<AppDbContext>(options => options.AddInterceptors(fault))));
        await using var scope = host.Services.CreateAsyncScope();

        var space = await CreateSpaceUnderATransactionAsync(scope.ServiceProvider);

        fault.Attempts.ShouldBe(2);
        (await CountFoldersOfAsync(space)).ShouldBe(5);
    }

    [Fact]
    public async Task AConnectionTheCallerOpened_StaysOpenWithItsSession_OnceTheEventsArePublished()
    {
        await using var scope = Fixture.Factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>().Database;
        await database.OpenConnectionAsync(TestToken);
        await database.ExecuteSqlAsync($"SELECT set_config('haversack.tests', 'kept', false)", TestToken);

        var space = await CreateSpaceUnderATransactionAsync(scope.ServiceProvider);

        (await CountFoldersOfAsync(space)).ShouldBe(5);
        database.GetDbConnection().State.ShouldBe(ConnectionState.Open);
        (await database
                .SqlQuery<string>($"SELECT coalesce(current_setting('haversack.tests', true), '') AS \"Value\"")
                .SingleAsync(TestToken))
            .ShouldBe("kept");
    }

    private async Task<Guid> CreateSpaceUnderATransactionAsync(IServiceProvider services)
    {
        var owner = UserId.Create(Guid.CreateVersion7());
        var space = Space.Create(owner, SpaceType.Campaign, new SpaceContent("Alpha", null, null), Clock.GetUtcNow());

        await services.GetRequiredService<IOwnerQuotaLock>().RunExclusivelyAsync(
            owner,
            FileCategory.Create("document"),
            token =>
            {
                services.GetRequiredService<ISpaceRepository>().Add(space);

                return services.GetRequiredService<IUnitOfWork>().SaveChangesAsync(token);
            },
            TestToken);

        return space.Id;
    }

    private Task<int> CountFoldersOfAsync(Guid spaceId) =>
        Database.CountAsync($"""SELECT COUNT(*) FROM library."Folders" WHERE "SpaceId" = '{spaceId}'""", TestToken);

    private sealed class FirstFolderInsertFault : DbCommandInterceptor
    {
        private int _attempts;

        public int Attempts => Volatile.Read(ref _attempts);

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("INSERT INTO library.\"Folders\"", StringComparison.Ordinal)
                && Interlocked.Increment(ref _attempts) == 1)
            {
                throw DatabaseServer.TransientFault();
            }

            return ValueTask.FromResult(result);
        }
    }
}
