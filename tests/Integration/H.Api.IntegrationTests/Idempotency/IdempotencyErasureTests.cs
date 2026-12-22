using Haversack.Api.IntegrationTests.Infrastructure;
using Haversack.Application.Core.Common.Idempotency;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace Haversack.Api.IntegrationTests.Idempotency;

public sealed class IdempotencyErasureTests(ApiFixture fixture) : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task AResponseWhoseAccountIsGone_IsErasedByTheSweep()
    {
        var (_, _, session) = await SignInAsync();
        var gone = Guid.CreateVersion7();
        await ClaimAsync(session.UserId);
        await ClaimAsync(gone);

        await SweepOrphanedUserDataAsync();

        (await CountResponsesOfAsync(gone)).ShouldBe(0);
        (await CountResponsesOfAsync(session.UserId)).ShouldBe(1);
    }

    private async Task ClaimAsync(Guid userId)
    {
        await using var scope = Fixture.Factory.Services.CreateAsyncScope();
        var key = IdempotencyKey.Create(userId, "a-key", "POST /api/v1/spaces", new string('a', 64), maxKeyLength: 128);

        var claim = await scope.ServiceProvider.GetRequiredService<IIdempotencyStore>().ClaimAsync(
            key.Value,
            Clock.GetUtcNow() + TimeSpan.FromDays(1),
            Clock.GetUtcNow() + TimeSpan.FromMinutes(1),
            TestToken);

        claim.Status.ShouldBe(IdempotencyStatus.Claimed);
    }

    private Task<int> CountResponsesOfAsync(Guid userId) =>
        Database.CountAsync($"""SELECT COUNT(*) FROM platform."IdempotencyKeys" WHERE "UserId" = '{userId}'""", TestToken);
}
