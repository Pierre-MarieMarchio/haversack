using Haversack.Application.Core.Common.Events;
using Haversack.Application.Core.Common.Idempotency;
using Haversack.Application.Core.Common.Ports;
using Haversack.Domain.Core.Common.Primitives;

namespace Haversack.Application.Core.Features.OrphanedUserData.Services.Consumers.AccountDeleted;

internal sealed class EraseIdempotentResponsesOnAccountDeletedConsumer(
    IIdempotencyStore store,
    IUserAccountDirectory accounts) : IDomainEventConsumer<UserAccountDeleted>, IUserDataErasurePolicy
{
    public async Task ConsumeAsync(UserAccountDeleted domainEvent, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        if (!await accounts.ExistsAsync(domainEvent.UserId, cancellationToken))
        {
            await ApplyAsync(domainEvent.UserId, cancellationToken);
        }
    }

    public async Task<bool> ApplyAsync(UserId owner, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(owner);

        return await store.EraseForUserAsync(owner, cancellationToken) > 0;
    }

    public Task<IReadOnlyList<UserId>> ListDataOwnerIdsAsync(
        UserId? after,
        int limit,
        CancellationToken cancellationToken = default) =>
        store.ListUserIdsAsync(after, limit, cancellationToken);
}
