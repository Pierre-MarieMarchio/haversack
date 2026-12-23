using Haversack.Application.Core.Common.Ports;
using Haversack.Application.Core.Common.Results;
using Haversack.Application.Features.Spaces.Configuration.Options;
using Haversack.Application.Features.Spaces.Model.Dtos;
using Haversack.Application.Features.Spaces.Ports.SpaceUsageQueries;
using Haversack.Application.Features.Spaces.UseCases.Queries.GetSpaceLimit;
using Haversack.Application.UnitTests.TestDoubles;
using Haversack.Domain.Core.Common.Primitives;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Haversack.Application.UnitTests.Features.Spaces.UseCases.Queries.GetSpaceLimit;

public sealed class GetSpaceLimitTests
{
    private static readonly UserId _callerId = UserId.Create(Guid.CreateVersion7());

    private readonly ISpaceUsageQueries _usage = Substitute.For<ISpaceUsageQueries>();

    private static CancellationToken TestToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AnAnonymousCaller_IsRefused_AndNothingIsCounted()
    {
        var result = await UseCaseFor(StubCurrentUser.Anonymous).Handle(new GetSpaceLimitQuery(), TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Type.ShouldBe(ErrorType.Unauthorized);
        await _usage.DidNotReceive().CountActiveForOwnerAsync(Arg.Any<UserId>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task TheAnswer_IsTheCallersCountAndTheConfiguredLimit_EvenAboveIt()
    {
        _usage.CountActiveForOwnerAsync(_callerId, Arg.Any<CancellationToken>()).Returns(6);

        var result = await UseCaseFor(StubCurrentUser.WithId(_callerId)).Handle(new GetSpaceLimitQuery(), TestToken);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(new SpaceLimitDto(6, 5));
    }

    private GetSpaceLimitQueryHandler UseCaseFor(ICurrentUser currentUser) =>
        new(_usage, currentUser, Options.Create(new SpacesOptions { MaxActiveSpaces = 5 }));
}
