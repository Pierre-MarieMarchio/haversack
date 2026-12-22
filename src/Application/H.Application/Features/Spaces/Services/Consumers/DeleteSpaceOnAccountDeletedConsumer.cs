using Haversack.Application.Core.Common.Events;
using Haversack.Application.Core.Common.Ports;
using Haversack.Application.Features.Spaces.Ports.SpaceQueries;
using Haversack.Domain.Core.Common.Primitives;
using Haversack.Domain.Features.Spaces.Repositories;

namespace Haversack.Application.Features.Spaces.Services.Consumers;

internal sealed class DeleteSpaceOnAccountDeletedConsumer(
    ISpaceRepository repository,
    ISpaceQueries queries,
    IEnumerable<ISpaceContentErasure> contents,
    IUserAccountDirectory accounts,
    IUnitOfWork unitOfWork) : IDomainEventConsumer<UserAccountDeleted>, IUserDataErasurePolicy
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

        var owned = await repository.GetForOwnerAsync(owner, cancellationToken);

        if (owned.Count == 0)
        {
            return false;
        }

        Guid[] spaceIds = [.. owned.Select(space => space.Id)];

        foreach (var content in contents)
        {
            await content.PrepareAsync(spaceIds, cancellationToken);
        }

        foreach (var aggregate in owned)
        {
            repository.Remove(aggregate);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return true;
    }

    public Task<IReadOnlyList<UserId>> ListDataOwnerIdsAsync(
        UserId? after,
        int limit,
        CancellationToken cancellationToken = default) =>
        queries.ListDataOwnerIdsAsync(after, limit, cancellationToken);
}
