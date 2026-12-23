using Haversack.Application.Core.Common.Ports;
using Haversack.Application.Features.Spaces.Configuration.Options;
using Haversack.Application.Features.Spaces.Ports.SpaceUsageQueries;
using Haversack.Application.Features.Spaces.UseCases.Commands.CreateSpace;
using Haversack.Application.UnitTests.TestDoubles;
using Haversack.Domain.Core.Common.Primitives;
using Haversack.Domain.Features.Spaces.Model.Entities;
using Haversack.Domain.Features.Spaces.Repositories;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Haversack.Application.UnitTests.Features.Spaces.UseCases.Commands.CreateSpace;

public sealed class CreateSpaceTests
{
    private static readonly UserId _callerId = UserId.Create(Guid.CreateVersion7());

    private readonly ISpaceRepository _repository = Substitute.For<ISpaceRepository>();
    private readonly ISpaceUsageQueries _usage = Substitute.For<ISpaceUsageQueries>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();

    private static CancellationToken TestToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ACallerAtTheConfiguredLimit_IsRefused_AndNothingIsAddedOrSaved()
    {
        _usage.CountActiveForOwnerAsync(_callerId, Arg.Any<CancellationToken>()).Returns(2);

        var result = await UseCase(new RecordingSpaceLimitLock(), limit: 2).Handle(ACampaign(), TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Code.ShouldBe("space.limitReached");
        _repository.DidNotReceive().Add(Arg.Any<Space>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AWaitForTheLockPastItsLimit_IsAnsweredBusy_AndNothingIsAddedOrSaved()
    {
        var result = await UseCase(new RecordingSpaceLimitLock { TimesOut = true }).Handle(ACampaign(), TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Code.ShouldBe("space.limitBusy");
        _repository.DidNotReceive().Add(Arg.Any<Space>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task TheCountAndTheWrite_HappenWhileTheLockIsHeldForTheCaller()
    {
        var limitLock = new RecordingSpaceLimitLock();
        UserId? heldAtTheCount = null;
        UserId? heldAtTheSave = null;
        _usage.CountActiveForOwnerAsync(_callerId, Arg.Any<CancellationToken>()).Returns(_ =>
        {
            heldAtTheCount = limitLock.HeldFor;

            return 2;
        });
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(_ =>
        {
            heldAtTheSave = limitLock.HeldFor;

            return 1;
        });

        var result = await UseCase(limitLock).Handle(ACampaign(), TestToken);

        result.IsSuccess.ShouldBeTrue();
        heldAtTheCount.ShouldBe(_callerId);
        heldAtTheSave.ShouldBe(_callerId);
        _repository.Received(1).Add(Arg.Is<Space>(space => space.OwnerId == _callerId));
    }

    private static CreateSpaceCommand ACampaign() => new("Alpha", null, null, "CAMPAIGN");

    private CreateSpaceCommandHandler UseCase(RecordingSpaceLimitLock limitLock, int limit = 3) => new(
        _repository,
        _usage,
        limitLock,
        _unitOfWork,
        StubCurrentUser.WithId(_callerId),
        TimeProvider.System,
        Options.Create(new SpacesOptions { MaxActiveSpaces = limit }));
}
