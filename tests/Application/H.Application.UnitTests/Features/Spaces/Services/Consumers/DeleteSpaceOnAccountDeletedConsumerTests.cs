using Haversack.Application.Core.Common.Events;
using Haversack.Application.Core.Common.Ports;
using Haversack.Application.Features.Spaces.Ports.SpaceQueries;
using Haversack.Application.Features.Spaces.Services.Consumers;
using Haversack.Domain.Core.Common.Primitives;
using Haversack.Domain.Features.Spaces.Model.Entities;
using Haversack.Domain.Features.Spaces.Model.ValueObjects;
using Haversack.Domain.Features.Spaces.Repositories;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Haversack.Application.UnitTests.Features.Spaces.Services.Consumers;

public sealed class DeleteSpaceOnAccountDeletedConsumerTests
{
    private static readonly UserId _ownerId = UserId.Create(Guid.CreateVersion7());

    private readonly ISpaceRepository _repository = Substitute.For<ISpaceRepository>();
    private readonly IUserAccountDirectory _accounts = Substitute.For<IUserAccountDirectory>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly ISpaceContentErasure _folders = Substitute.For<ISpaceContentErasure>();
    private readonly ISpaceContentErasure _sessions = Substitute.For<ISpaceContentErasure>();
    private readonly Space _space = Space.Create(_ownerId, SpaceType.Campaign, new SpaceContent("Alpha", null, null), DateTimeOffset.UnixEpoch);

    private static CancellationToken TestToken => TestContext.Current.CancellationToken;

    public DeleteSpaceOnAccountDeletedConsumerTests() =>
        _repository.GetForOwnerAsync(_ownerId, Arg.Any<CancellationToken>())
            .Returns((IReadOnlyList<Space>)[_space]);

    [Fact]
    public async Task AnAccountThatIsGone_HasItsSpacesRemoved()
    {
        await Consumer().ConsumeAsync(new UserAccountDeleted(_ownerId, DateTimeOffset.UtcNow), TestToken);

        _repository.Received(1).Remove(_space);
        await _unitOfWork.Received(1).SaveChangesAsync(TestToken);
    }

    [Fact]
    public async Task EveryContentOfItsSpaces_IsPreparedBeforeTheOneSaveThatRemovesThem()
    {
        await Consumer().ApplyAsync(_ownerId, TestToken);

        Received.InOrder(() =>
        {
            _folders.PrepareAsync(Arg.Is<IReadOnlyList<Guid>>(ids => ids.SequenceEqual(new[] { _space.Id })), TestToken);
            _sessions.PrepareAsync(Arg.Is<IReadOnlyList<Guid>>(ids => ids.SequenceEqual(new[] { _space.Id })), TestToken);
            _unitOfWork.SaveChangesAsync(TestToken);
        });
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AnAccountThatStillExists_KeepsItsSpaces()
    {
        _accounts.ExistsAsync(_ownerId, Arg.Any<CancellationToken>()).Returns(true);

        await Consumer().ConsumeAsync(new UserAccountDeleted(_ownerId, DateTimeOffset.UtcNow), TestToken);

        _repository.ReceivedCalls().ShouldBeEmpty();
        _folders.ReceivedCalls().ShouldBeEmpty();
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private DeleteSpaceOnAccountDeletedConsumer Consumer() =>
        new(_repository, Substitute.For<ISpaceQueries>(), [_folders, _sessions], _accounts, _unitOfWork);
}
