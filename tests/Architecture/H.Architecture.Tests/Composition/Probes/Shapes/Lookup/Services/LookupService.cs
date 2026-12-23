using Haversack.Architecture.Tests.Composition.Probes.Shapes.Catalogue.Ports.ShelfQueries;

namespace Haversack.Architecture.Tests.Composition.Probes.Shapes.Lookup.Services;

internal sealed class LookupService(IShelfQueries shelves)
{
    public IShelfQueries Shelves { get; } = shelves;
}
