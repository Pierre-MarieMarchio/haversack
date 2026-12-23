using Haversack.Architecture.Tests.Composition.Probes.Shapes.Catalogue.Ports.ShelfStore;

namespace Haversack.Architecture.Tests.Composition.Probes.Shapes.Lookup.Services;

internal sealed class StoreReaderService(IShelfStore shelves)
{
    public IShelfStore Shelves { get; } = shelves;
}
