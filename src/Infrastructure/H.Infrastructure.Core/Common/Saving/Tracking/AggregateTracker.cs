using System.Linq.Expressions;
using Haversack.Domain.Core.Common.Abstractions;
using Haversack.Domain.Core.Common.Primitives;

namespace Haversack.Infrastructure.Core.Common.Saving.Tracking;

public abstract class AggregateTracker<TAggregate, TRecord>(
    Expression<Func<TRecord, uint>> version,
    Action<TAggregate, TRecord> writeTo)
    : KeyedAggregateTracker<TAggregate, TRecord>(aggregate => aggregate.Id, version, writeTo)
    where TAggregate : AggregateRoot<Guid>, IVersioned, IAuditable
    where TRecord : class, IAuditable;
