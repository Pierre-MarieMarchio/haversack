using Haversack.Domain.Core.Common.Exceptions;

namespace Haversack.Domain.Features.Library.Model.ValueObjects;

public sealed record DocumentId
{
    private DocumentId(Guid value) => Value = value;

    public Guid Value { get; }

    public static DocumentId Create(Guid value) =>
        value == Guid.Empty
            ? throw new DomainException("A document id cannot be empty: it would name no document.")
            : new DocumentId(value);

    public static DocumentId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}
