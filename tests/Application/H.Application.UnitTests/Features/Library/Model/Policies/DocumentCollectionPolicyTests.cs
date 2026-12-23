using Haversack.Application.Core.Common.Collections;
using Haversack.Application.Features.Library.Model.Policies;
using Shouldly;
using Xunit;

namespace Haversack.Application.UnitTests.Features.Library.Model.Policies;

public sealed class DocumentCollectionPolicyTests
{
    [Fact]
    public void TheLastChange_IsOffsetOnly() =>
        DocumentCollectionPolicy.Instance.SortableFields
            .Single(field => field.Name == DocumentCollectionPolicy.LastModifiedAtField)
            .SupportsKeyset.ShouldBeFalse();

    [Fact]
    public void TheWhitelist_IsOneFieldWide() =>
        DocumentCollectionPolicy.Instance.SortableFields.Count.ShouldBe(1);

    [Fact]
    public void TheDefaultSort_PutsTheLastChangedFirst()
    {
        var parsed = SortOrder.Parse(
            DocumentCollectionPolicy.Instance.DefaultSort,
            DocumentCollectionPolicy.Instance);

        parsed.IsSuccess.ShouldBeTrue();
        parsed.Value.Terms.Count.ShouldBe(1);
        parsed.Value.Terms[0].Field.ShouldBe(DocumentCollectionPolicy.LastModifiedAtField);
        parsed.Value.Terms[0].Direction.ShouldBe(
            Haversack.Application.Core.Common.Collections.SortDirection.Descending);
    }

    [Fact]
    public void TheDefaultPage_HoldsTwentyDocuments() =>
        DocumentCollectionPolicy.Instance.DefaultPageSize.ShouldBe(20);

    [Fact]
    public void APage_HoldsAHundredDocumentsAtMost() =>
        DocumentCollectionPolicy.Instance.MaxPageSize.ShouldBe(100);
}
