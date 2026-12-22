using Haversack.Domain.Core.Common.Primitives;

namespace Haversack.Architecture.Tests.Composition.Probes.Features.Widgets;

internal sealed class WidgetShelf(Guid id, Guid spaceId) : AggregateRoot<Guid>(id)
{
    public Guid SpaceId { get; } = spaceId;
}

internal sealed record ListShelvesQuery(Guid SpaceId);

internal sealed record ArchiveShelvesCommand(Guid SpaceId);

internal sealed record RenameShelfCommand(Guid ShelfId);

internal sealed record SweepShelvesCommand;
