using Haversack.Architecture.Tests.Composition.Probes.Shapes.Counter.Ports.CounterQueries;

namespace Haversack.Architecture.Tests.Composition.Probes.Shapes.Counter.Services;

internal sealed class CounterService(ICounterQueries queries)
{
    public ICounterQueries Queries { get; } = queries;
}
