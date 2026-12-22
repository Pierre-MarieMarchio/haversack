using Haversack.Application.Core.Common.Collections;
using Haversack.Application.Core.Common.Policies;

namespace Haversack.Application.Features.Spaces.Model.Policies;

public sealed class SpaceCollectionPolicy : ICollectionPolicy
{
    public const string LastModifiedAtField = "lastModifiedAt";

    public static readonly SpaceCollectionPolicy Instance = new();

    public IReadOnlyList<SortableField> SortableFields { get; } =
    [
        SortableField.OffsetOnly(LastModifiedAtField),
    ];

    public string DefaultSort => "lastModifiedAt:desc";

    public int MaxSortTerms => 1;

    public int MaxPageSize => 100;

    public int DefaultPageSize => 20;
}
