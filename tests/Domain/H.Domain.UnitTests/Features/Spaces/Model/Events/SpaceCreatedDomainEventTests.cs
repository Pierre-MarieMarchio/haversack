using Haversack.Domain.Core.Common.Events;
using Haversack.Domain.Features.Spaces.Model.Events;
using Shouldly;
using Xunit;

namespace Haversack.Domain.UnitTests.Features.Spaces.Model.Events;

public sealed class SpaceCreatedDomainEventTests
{
    private static readonly DateTimeOffset _occurredOn = new(2026, 8, 3, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void TheEvent_CarriesWhatItWasGiven()
    {
        var guid0 = Guid.CreateVersion7();

        var domainEvent = new SpaceCreatedDomainEvent(guid0, _occurredOn);

        domainEvent.SpaceId.ShouldBe(guid0);
        domainEvent.OccurredOn.ShouldBe(_occurredOn);
    }

    [Fact]
    public void TheEvent_IsADomainEvent() =>
        typeof(IDomainEvent).IsAssignableFrom(typeof(SpaceCreatedDomainEvent)).ShouldBeTrue();
}
