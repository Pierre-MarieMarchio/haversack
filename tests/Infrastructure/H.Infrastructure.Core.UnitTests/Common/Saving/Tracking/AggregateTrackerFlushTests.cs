using Haversack.Domain.Core.Common.Abstractions;
using Haversack.Infrastructure.Core.Common.Contexts;
using Haversack.Infrastructure.Core.Common.Saving.Tracking;
using Haversack.Infrastructure.Core.UnitTests.Common.Saving.DomainEvents;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Xunit;

namespace Haversack.Infrastructure.Core.UnitTests.Common.Saving.Tracking;

public sealed class AggregateTrackerFlushTests
{
    private static readonly DateTimeOffset _at = new(2026, 5, 6, 7, 8, 9, TimeSpan.Zero);

    private readonly List<Probe> _written = [];

    [Fact]
    public void FlushTo_WritesEachLiveAggregate_AndLeavesARemovedOneAlone()
    {
        using var context = new ProbeContext();
        var tracker = new ProbeTracker((probe, _) => _written.Add(probe));
        var (live, liveRecord) = AttachedProbe(context);
        var (removed, removedRecord) = AttachedProbe(context);

        tracker.Track(live, liveRecord);
        tracker.Track(removed, removedRecord);
        context.Probes.Remove(removedRecord);
        tracker.MarkRemoved(removed, removedRecord);

        tracker.FlushTo(context);

        _written.ShouldBe(
            [live],
            "a removed aggregate's row is staged for deletion; writing the domain onto it would turn the "
            + "delete back into an update of a row the use case meant to remove.");
    }

    [Fact]
    public void FlushTo_ComparesTheRowAgainstTheVersionTheAggregateWasRead()
    {
        using var context = new ProbeContext();
        var tracker = new ProbeTracker();
        var (probe, record) = AttachedProbe(context);
        ((IVersioned)probe).SetVersion(7);
        record.Version = 9;

        tracker.Track(probe, record);
        tracker.FlushTo(context);

        context.Entry(record).Property(row => row.Version).OriginalValue.ShouldBe(
            7u,
            "the update must name the version the caller read, or a concurrent write in between "
            + "would be overwritten without a conflict.");
    }

    [Fact]
    public void FlushTo_MovesTheVersionOfARoot_ThatGainsAChild()
    {
        using var context = new FamilyContext();
        var tracker = new FamilyTracker((_, record) => record.Children.Add(Child(record.Id, "added")));
        var (probe, record) = AttachedFamily(context, "kept");

        tracker.Track(probe, record);
        tracker.FlushTo(context);

        ShouldMoveTheVersion(context, record);
    }

    [Fact]
    public void FlushTo_MovesTheVersionOfARoot_ThatOnlyLosesAChild()
    {
        using var context = new FamilyContext();
        var tracker = new FamilyTracker((_, record) => record.Children.Remove(record.Children.Last()));
        var (probe, record) = AttachedFamily(context, "kept", "dropped");

        tracker.Track(probe, record);
        tracker.FlushTo(context);

        ShouldMoveTheVersion(context, record);
    }

    [Fact]
    public void FlushTo_MovesTheVersionOfARoot_WhoseChildIsModifiedInPlace()
    {
        using var context = new FamilyContext();
        var tracker = new FamilyTracker((_, record) => record.Children.Single().Note = "rewritten");
        var (probe, record) = AttachedFamily(context, "kept");

        tracker.Track(probe, record);
        tracker.FlushTo(context);

        ShouldMoveTheVersion(context, record);
    }

    [Fact]
    public void FlushTo_LeavesARootAlone_WhenNoChildChanges()
    {
        using var context = new FamilyContext();
        var tracker = new FamilyTracker((_, record) => record.Children.Single().Note = string.Empty);
        var (probe, record) = AttachedFamily(context, "kept");

        tracker.Track(probe, record);
        tracker.FlushTo(context);

        context.Entry(record).State.ShouldBe(
            EntityState.Unchanged,
            "a save that changes nothing must not spend the version another caller read.");
    }

    [Fact]
    public void FlushTo_MovesOnlyTheVersionOfTheRoot_WhoseChildChanges()
    {
        using var context = new FamilyContext();
        var (untouched, untouchedRecord) = AttachedFamily(context, "kept");
        var (changed, changedRecord) = AttachedFamily(context, "kept");
        var tracker = new FamilyTracker((probe, record) =>
        {
            if (probe == changed)
            {
                record.Children.Add(Child(record.Id, "added"));
            }
        });

        tracker.Track(untouched, untouchedRecord);
        tracker.Track(changed, changedRecord);
        tracker.FlushTo(context);

        ShouldMoveTheVersion(context, changedRecord);
        context.Entry(untouchedRecord).State.ShouldBe(
            EntityState.Unchanged,
            "a child belongs to one root: moving the others would refuse writes that conflict with nothing.");
    }

    [Fact]
    public void FlushTo_LeavesTheOtherRootAlone_WhenARootChangesOnlyItsOwnRow()
    {
        using var context = new FamilyContext();
        var (untouched, untouchedRecord) = AttachedFamily(context, "kept");
        var (renamed, renamedRecord) = AttachedFamily(context, "kept");
        var tracker = new FamilyTracker((probe, record) =>
        {
            if (probe == renamed)
            {
                record.Name = "renamed";
            }
        });

        tracker.Track(untouched, untouchedRecord);
        tracker.Track(renamed, renamedRecord);
        tracker.FlushTo(context);

        context.Entry(untouchedRecord).State.ShouldBe(
            EntityState.Unchanged,
            "another root's row is no child of this one.");
    }

    [Fact]
    public void FlushTo_LeavesARootAlone_WhenAnEntityThatIsNotItsChildCarriesItsForeignKey()
    {
        using var context = new FamilyContext();
        var (probe, record) = AttachedFamily(context, "kept");
        var neighbour = new NeighbourRecord { Id = Guid.NewGuid(), ParentId = record.Id };
        context.Attach(neighbour);
        var tracker = new FamilyTracker((_, _) => neighbour.Note = "rewritten");

        tracker.Track(probe, record);
        tracker.FlushTo(context);

        context.Entry(record).State.ShouldBe(
            EntityState.Unchanged,
            "a child is told by its type: a property of the same name on another entity makes it none.");
    }

    [Fact]
    public void FlushTo_MovesTheVersionOfARoot_ThatLosesAChildWithAKeyOfItsOwn()
    {
        using var context = new FamilyContext();
        var tracker = new FamilyTracker(
            (_, record) => record.OptionalChildren.Remove(record.OptionalChildren.Single()));
        var (probe, record) = AttachedFamily(context);
        context.Attach(new OptionalChildRecord { Id = Guid.NewGuid(), ParentId = record.Id });

        tracker.Track(probe, record);
        tracker.FlushTo(context);

        ShouldMoveTheVersion(context, record);
    }

    [Fact]
    public void FlushTo_MovesTheVersionOfEveryRoot_WhoseChildrenChange()
    {
        using var context = new FamilyContext();
        var tracker = new FamilyTracker((_, record) => record.Children.Add(Child(record.Id, "added")));
        var (first, firstRecord) = AttachedFamily(context, "kept");
        var (second, secondRecord) = AttachedFamily(context, "kept");

        tracker.Track(first, firstRecord);
        tracker.Track(second, secondRecord);
        tracker.FlushTo(context);

        ShouldMoveTheVersion(context, firstRecord);
        ShouldMoveTheVersion(context, secondRecord);
    }

    [Fact]
    public void FlushTo_MovesTheVersionOfBothRoots_WhenAChildMovesFromOneToTheOther()
    {
        using var context = new FamilyContext();
        var (source, sourceRecord) = AttachedFamily(context);
        var (destination, destinationRecord) = AttachedFamily(context);
        var child = new OptionalChildRecord { Id = Guid.NewGuid(), ParentId = sourceRecord.Id };
        context.Attach(child);
        var tracker = new FamilyTracker((_, _) => child.ParentId = destinationRecord.Id);

        tracker.Track(source, sourceRecord);
        tracker.Track(destination, destinationRecord);
        tracker.FlushTo(context);

        ShouldMoveTheVersion(context, sourceRecord);
        ShouldMoveTheVersion(context, destinationRecord);
    }

    [Fact]
    public void FlushTo_MovesTheVersionOfARoot_WhoseOneToOneChildIsModified()
    {
        using var context = new FamilyContext();
        var tracker = new FamilyTracker((_, record) => record.OnlyChild!.Note = "rewritten");
        var (probe, record) = AttachedFamily(context);
        context.Attach(new OnlyChildRecord { Id = Guid.NewGuid(), ParentId = record.Id });

        tracker.Track(probe, record);
        tracker.FlushTo(context);

        ShouldMoveTheVersion(context, record);
    }

    [Fact]
    public void FlushTo_LeavesARootAlone_WhenTheRecordItReferencesChanges()
    {
        using var context = new FamilyContext();
        var probe = Probe.Create(_at);
        var neighbour = new NeighbourRecord { Id = Guid.NewGuid() };
        var record = new FamilyRecord { Id = probe.Id, Neighbour = neighbour };
        context.Attach(record);
        // Only a changed record of the root's own type is ever read against the key of a reference.
        var (renamed, renamedRecord) = AttachedFamily(context);
        var tracker = new FamilyTracker((written, row) =>
        {
            neighbour.Note = "rewritten";

            if (written == renamed)
            {
                row.Name = "renamed";
            }
        });

        tracker.Track(probe, record);
        tracker.Track(renamed, renamedRecord);
        tracker.FlushTo(context);

        context.Entry(record).State.ShouldBe(
            EntityState.Unchanged,
            "what a root refers to is no part of it, and others may refer to it too.");
    }

    private static void ShouldMoveTheVersion(DbContext context, FamilyRecord record) =>
        context.Entry(record).Property(row => row.LastModifiedAt).IsModified.ShouldBeTrue(
            "the version is the root row's: a save that writes only child rows leaves it where it was, and "
            + "the next caller overwrites the change without a conflict.");

    private static (Probe Probe, FamilyRecord Record) AttachedFamily(DbContext context, params string[] children)
    {
        var probe = Probe.Create(_at);
        var record = new FamilyRecord { Id = probe.Id };

        foreach (string value in children)
        {
            record.Children.Add(Child(record.Id, value));
        }

        context.Attach(record);

        return (probe, record);
    }

    private static ChildRecord Child(Guid parentId, string value) => new() { ParentId = parentId, Value = value };

    private static (Probe Probe, ProbeRecord Record) AttachedProbe(DbContext context)
    {
        var probe = Probe.Create(_at);
        var record = new ProbeRecord { Id = probe.Id };
        context.Attach(record);

        return (probe, record);
    }

    private sealed class FamilyTracker(Action<Probe, FamilyRecord> writeTo)
        : AggregateTracker<Probe, FamilyRecord>(record => record.Version, writeTo);

    private sealed class FamilyContext() : DbContext(
        new DbContextOptionsBuilder<FamilyContext>()
            .UseDatabase(DatabaseProvider.DesignTimeConnectionString)
            .Options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ChildRecord>().HasKey(child => new { child.ParentId, child.Value });

            modelBuilder.Entity<FamilyRecord>()
                .HasMany(record => record.Children)
                .WithOne()
                .HasForeignKey(child => child.ParentId);

            modelBuilder.Entity<FamilyRecord>()
                .HasMany(record => record.OptionalChildren)
                .WithOne()
                .HasForeignKey(child => child.ParentId);

            modelBuilder.Entity<FamilyRecord>()
                .HasOne(record => record.OnlyChild)
                .WithOne()
                .HasForeignKey<OnlyChildRecord>(child => child.ParentId);

            modelBuilder.Entity<FamilyRecord>()
                .HasOne(record => record.Neighbour)
                .WithMany()
                .HasForeignKey(record => record.NeighbourId);
        }
    }

    private sealed class FamilyRecord : IAuditable
    {
        public Guid Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public ICollection<ChildRecord> Children { get; } = [];

        public ICollection<OptionalChildRecord> OptionalChildren { get; } = [];

        public OnlyChildRecord? OnlyChild { get; set; }

        public Guid? NeighbourId { get; set; }

        public NeighbourRecord? Neighbour { get; set; }

        public uint Version { get; set; }

        public DateTimeOffset CreatedAt { get; set; }

        public Guid? CreatedBy { get; set; }

        public DateTimeOffset? LastModifiedAt { get; set; }

        public Guid? LastModifiedBy { get; set; }

        void IAuditable.SetCreated(DateTimeOffset at, Guid? by)
        {
            CreatedAt = at;
            CreatedBy = by;
        }

        void IAuditable.SetLastModified(DateTimeOffset at, Guid? by)
        {
            LastModifiedAt = at;
            LastModifiedBy = by;
        }
    }

    private sealed class ChildRecord
    {
        public Guid ParentId { get; set; }

        public string Value { get; set; } = string.Empty;

        public string Note { get; set; } = string.Empty;
    }

    private sealed class OptionalChildRecord
    {
        public Guid Id { get; set; }

        public Guid? ParentId { get; set; }
    }

    private sealed class OnlyChildRecord
    {
        public Guid Id { get; set; }

        public Guid ParentId { get; set; }

        public string Note { get; set; } = string.Empty;
    }

    private sealed class NeighbourRecord
    {
        public Guid Id { get; set; }

        public Guid ParentId { get; set; }

        public string Note { get; set; } = string.Empty;
    }
}
