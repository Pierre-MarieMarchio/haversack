using Haversack.Application.Core.Common.Collections;
using Haversack.Application.Features.Spaces.Model.Policies;
using Shouldly;
using Xunit;

namespace Haversack.Application.UnitTests.Features.Spaces.Model.Policies;

public sealed class SpaceCollectionPolicyTests
{
    [Fact]
    public void TheLastChange_IsOffsetOnly() =>
        SpaceCollectionPolicy.Instance.SortableFields
            .Single(field => field.Name == SpaceCollectionPolicy.LastModifiedAtField)
            .SupportsKeyset.ShouldBeFalse();

    [Fact]
    public void TheWhitelist_IsOneFieldWide() =>
        SpaceCollectionPolicy.Instance.SortableFields.Count.ShouldBe(1);

    [Fact]
    public void TheDefaultSort_PutsTheLastChangedFirst()
    {
        var parsed = SortOrder.Parse(
            SpaceCollectionPolicy.Instance.DefaultSort,
            SpaceCollectionPolicy.Instance);

        parsed.IsSuccess.ShouldBeTrue();
        parsed.Value.Terms.Count.ShouldBe(1);
        parsed.Value.Terms[0].Field.ShouldBe(SpaceCollectionPolicy.LastModifiedAtField);
        parsed.Value.Terms[0].Direction.ShouldBe(
            Haversack.Application.Core.Common.Collections.SortDirection.Descending);
    }

    [Fact]
    public void TheDefaultPage_HoldsTwentySpaces() =>
        SpaceCollectionPolicy.Instance.DefaultPageSize.ShouldBe(20);
}
