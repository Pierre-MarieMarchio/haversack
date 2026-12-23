using Haversack.Api.IntegrationTests.Infrastructure;
using Haversack.Application.Features.Files.Ports.OwnerQuotaLock;
using Haversack.Domain.Core.Common.Primitives;
using Haversack.Domain.Features.Files.Model.ValueObjects;
using Haversack.Infrastructure.Persistence.Common.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace Haversack.Api.IntegrationTests.Files;

public sealed class OwnerQuotaLockWaitLimitTests(ApiFixture fixture) : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task TheWaitLimit_OfTenSeconds_EndsWithTheTransaction_OnTheConnectionThatTookTheLock()
    {
        await using var scope = Fixture.Factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>().Database;

        await database.OpenConnectionAsync(TestToken);
        string before = await LockTimeoutAsync(database);

        string during = await scope.ServiceProvider.GetRequiredService<IOwnerQuotaLock>().RunExclusivelyAsync(
            UserId.Create(Guid.CreateVersion7()),
            FileCategory.Create("document"),
            _ => LockTimeoutAsync(database),
            TestToken);

        during.ShouldBe("10s");
        (await LockTimeoutAsync(database)).ShouldBe(before, "the connection goes on serving queries after the lock's transaction.");
    }

    private static Task<string> LockTimeoutAsync(DatabaseFacade database) =>
        database.SqlQuery<string>($"SELECT current_setting('lock_timeout') AS \"Value\"").SingleAsync(TestToken);
}
