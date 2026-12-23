using Haversack.Application.Core.Common.Collections;
using Haversack.Application.Features.Library.Model.Policies;
using Haversack.Infrastructure.Core.Common.Contexts;
using Haversack.Infrastructure.Persistence.Common.Contexts;
using Haversack.Infrastructure.Persistence.Features.Library.Access.Queries;
using Haversack.Infrastructure.Persistence.Features.Library.Rows.Models;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Xunit;

namespace Haversack.Infrastructure.Persistence.UnitTests.Features.Library.Access.Queries;

public sealed class DocumentSortMapTests
{
    private static readonly DocumentCollectionPolicy _policy = DocumentCollectionPolicy.Instance;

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
        OrderedSql($"{DocumentCollectionPolicy.LastModifiedAtField}:asc")
            .ShouldEndWith("ORDER BY d.\"LastChangedAt\", d.\"Id\"");

    [Fact]
    public void ApplyOrder_TheFeaturesDefaultSort_IsLastChangedFirst() =>
        OrderedSql(_policy.DefaultSort)
            .ShouldEndWith("ORDER BY d.\"LastChangedAt\" DESC, d.\"Id\" DESC");

    private static string OrderedSql(string sort)
    {
        using var context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseDatabase(DatabaseProvider.DesignTimeConnectionString)
            .Options);

        return DocumentSortMap.Table
            .ApplyOrder(context.Set<DocumentRecord>(), SortOrder.Parse(sort, _policy).Value)
            .ToQueryString()
            .TrimEnd();
    }
}
