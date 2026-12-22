using Haversack.Application.Core.Common.Events;
using Haversack.Application.Core.Common.Idempotency;
using Haversack.Application.Core.Common.Ports;
using Haversack.Application.Core.Features.OrphanedUserData.Services.Consumers.AccountDeleted;
using Haversack.Domain.Core.Common.Primitives;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Haversack.Application.Core.UnitTests.Features.OrphanedUserData.Services.Consumers.AccountDeleted;

public sealed class EraseIdempotentResponsesOnAccountDeletedConsumerTests
{
    private static readonly UserId _ownerId = UserId.Create(Guid.CreateVersion7());

    private readonly IIdempotencyStore _store = Substitute.For<IIdempotencyStore>();
    private readonly IUserAccountDirectory _accounts = Substitute.For<IUserAccountDirectory>();

    private static CancellationToken TestToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AnAccountThatIsGone_HasItsResponsesErased()
    {
        await Consumer().ConsumeAsync(new UserAccountDeleted(_ownerId, DateTimeOffset.UtcNow), TestToken);

        await _store.Received(1).EraseForUserAsync(_ownerId, TestToken);
    }

    [Fact]
    public async Task AnAccountThatStillExists_KeepsItsResponses()
    {
        _accounts.ExistsAsync(_ownerId, Arg.Any<CancellationToken>()).Returns(true);

        await Consumer().ConsumeAsync(new UserAccountDeleted(_ownerId, DateTimeOffset.UtcNow), TestToken);

        _store.ReceivedCalls().ShouldBeEmpty();
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(2, true)]
    public async Task ThePolicy_SaysWhetherItErasedAnything(int erased, bool expected)
    {
        _store.EraseForUserAsync(_ownerId, Arg.Any<CancellationToken>()).Returns(erased);

        (await Consumer().ApplyAsync(_ownerId, TestToken)).ShouldBe(expected);
    }

    private EraseIdempotentResponsesOnAccountDeletedConsumer Consumer() => new(_store, _accounts);
}
