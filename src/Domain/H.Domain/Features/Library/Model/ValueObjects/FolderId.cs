using Haversack.Domain.Core.Common.Exceptions;

namespace Haversack.Domain.Features.Library.Model.ValueObjects;

public sealed record FolderId
{
    private FolderId(Guid value) => Value = value;

    public Guid Value { get; }

    public static FolderId Create(Guid value) =>
        value == Guid.Empty
            ? throw new DomainException("A folder id cannot be empty: it would name no folder.")
            : new FolderId(value);

    public static FolderId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}
