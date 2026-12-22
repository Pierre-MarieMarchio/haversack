using Haversack.Api.Features.Spaces.Contracts.Mapping;
using Haversack.Application.Core.Common.Results;
using Haversack.Application.Features.Spaces.Model.Dtos;
using Haversack.Domain.Features.Spaces.Model.ValueObjects;
using Shouldly;
using Xunit;

namespace Haversack.Api.UnitTests.Features.Spaces.Contracts.Mapping;

public sealed class SpaceResponseMappingTests
{
    [Theory]
    [InlineData(SpaceType.Campaign, "CAMPAIGN")]
    [InlineData(SpaceType.OneShot, "ONE_SHOT")]
    public void ToResponse_NamesTheTypeAsTheContractDoes(SpaceType type, string expected)
    {
        var space = new SpaceDto(Guid.CreateVersion7(), "Alpha", null, null, type, DateTimeOffset.UnixEpoch, null);

        SpaceResponseMapping.ToResponse(space).Type.ShouldBe(expected);
    }

    [Theory]
    [InlineData(SpaceType.Campaign, "CAMPAIGN")]
    [InlineData(SpaceType.OneShot, "ONE_SHOT")]
    public void ToPageResponse_NamesTheTypeOfAnItemAsTheContractDoes(SpaceType type, string expected)
    {
        var page = PagedResult.Offset<SpaceSummaryDto>([new(Guid.CreateVersion7(), "Alpha", type)], 1, 20, 1);

        var response = SpaceResponseMapping.ToPageResponse(Result.Success(page));

        response.Value.Items.ShouldHaveSingleItem().Type.ShouldBe(expected);
    }
}
