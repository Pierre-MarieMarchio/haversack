using Haversack.Application.Core.Common.Collections;
using Haversack.Application.Features.Spaces.Model.Policies;
using Haversack.Infrastructure.Core.Common.Contexts;
using Haversack.Infrastructure.Persistence.Common.Contexts;
using Haversack.Infrastructure.Persistence.Features.Spaces.Access.Queries;
using Haversack.Infrastructure.Persistence.Features.Spaces.Rows.Models;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Xunit;

namespace Haversack.Infrastructure.Persistence.UnitTests.Features.Spaces.Access.Queries;

public sealed class SpaceSortMapTests
{
    private static readonly SpaceCollectionPolicy _policy = SpaceCollectionPolicy.Instance;

    public static TheoryData<string> WhitelistedFieldNames()
    {
        var names = _policy.SortableFields.Select(field => field.Name).ToList();

        names.ShouldNotBeEmpty("a policy without sortable fields would run this theory zero times and pass.");

        return [.. names];
    }

    [Theory]
    [MemberData(nameof(WhitelistedFieldNames))]
    public void ApplyOrder_EveryWhitelistedField_EndsTheOrderByWithTheIdTiebreaker(string field) =>
        OrderedSql(field).ShouldEndWith("\"Id\"");

    [Fact]
    public void ApplyOrder_LastModifiedAtAscending_ReadsTheLastChange() =>
        OrderedSql($"{SpaceCollectionPolicy.LastModifiedAtField}:asc")
            .ShouldEndWith("ORDER BY s.\"LastChangedAt\", s.\"Id\"");

    [Fact]
    public void ApplyOrder_TheFeaturesDefaultSort_IsLastChangedFirst() =>
        OrderedSql(_policy.DefaultSort)
            .ShouldEndWith("ORDER BY s.\"LastChangedAt\" DESC, s.\"Id\" DESC");

    private static string OrderedSql(string sort)
    {
        using var context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseDatabase(DatabaseProvider.DesignTimeConnectionString)
            .Options);

        return SpaceSortMap.Table
            .ApplyOrder(context.Set<SpaceRecord>(), SortOrder.Parse(sort, _policy).Value)
            .ToQueryString()
            .TrimEnd();
    }
}
