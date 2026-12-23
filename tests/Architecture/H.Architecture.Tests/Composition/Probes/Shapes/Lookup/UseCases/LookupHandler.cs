using Haversack.Architecture.Tests.Composition.Probes.Shapes.Catalogue.Ports.ShelfQueries;

namespace Haversack.Architecture.Tests.Composition.Probes.Shapes.Lookup.UseCases;

internal sealed class LookupHandler(IShelfQueries shelves)
{
    public IShelfQueries Shelves { get; } = shelves;
}
