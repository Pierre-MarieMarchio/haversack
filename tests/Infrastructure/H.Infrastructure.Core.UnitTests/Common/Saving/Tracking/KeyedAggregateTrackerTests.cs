using Haversack.Domain.Core.Common.Primitives;
using Haversack.Infrastructure.Core.Common.Saving.Tracking;
using Shouldly;
using Xunit;

namespace Haversack.Infrastructure.Core.UnitTests.Common.Saving.Tracking;

public sealed class KeyedAggregateTrackerTests : IDisposable
{
    private readonly ProbeContext _context = new();

    private readonly List<KeyedProbe> _written = [];

    private readonly KeyedProbeTracker _tracker;

    public KeyedAggregateTrackerTests() => _tracker = new KeyedProbeTracker((probe, _) => _written.Add(probe));

    public void Dispose() => _context.Dispose();

    [Fact]
    public void Find_AnswersTheAggregate_UnderTheGuidItsIdentifierCarries()
    {
        var (probe, record) = Tracked();

        _tracker.Find(probe.Id.Value).ShouldBeSameAs(probe);
        _tracker.FindRecord(probe.Id.Value).ShouldBeSameAs(record);
    }

    [Fact]
    public void FlushTo_WritesEachAggregate_KeptApartByItsIdentifier()
    {
        var (first, _) = Tracked();
        var (second, _) = Tracked();

        _tracker.FlushTo(_context);

        _written.ShouldBe([first, second], ignoreOrder: true);
    }

    [Fact]
    public void MarkRemoved_RetiresOnlyTheAggregate_OfThatIdentifier()
    {
        var (removed, removedRecord) = Tracked();
        var (kept, _) = Tracked();

        _tracker.MarkRemoved(removed, removedRecord);

        _tracker.IsRemoved(removed.Id.Value).ShouldBeTrue();
        _tracker.Find(removed.Id.Value).ShouldBeNull();
        _tracker.Find(kept.Id.Value).ShouldBeSameAs(kept);
    }

    private (KeyedProbe Probe, ProbeRecord Record) Tracked()
    {
        var probe = new KeyedProbe();
        var record = new ProbeRecord { Id = probe.Id.Value };
        _context.Attach(record);
        _tracker.Track(probe, record);

        return (probe, record);
    }

    private sealed record KeyedProbeId(Guid Value);

    private sealed class KeyedProbe() : AuditableAggregateRoot<KeyedProbeId>(new KeyedProbeId(Guid.CreateVersion7()));

    private sealed class KeyedProbeTracker(Action<KeyedProbe, ProbeRecord> writeTo)
        : KeyedAggregateTracker<KeyedProbe, ProbeRecord>(probe => probe.Id.Value, record => record.Version, writeTo);
}
