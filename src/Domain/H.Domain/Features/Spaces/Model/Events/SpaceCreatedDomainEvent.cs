using Haversack.Domain.Core.Common.Events;

namespace Haversack.Domain.Features.Spaces.Model.Events;

public sealed record SpaceCreatedDomainEvent(
    Guid SpaceId,
    DateTimeOffset OccurredOn) : IDomainEvent;
