using Haversack.Application.Core.Common.Events;
using Haversack.Domain.Features.Spaces.Model.Events;

namespace Haversack.Application.Features.Library.Services.Consumers.SpaceCreated;

internal sealed class CreateStarterFoldersOnSpaceCreatedConsumer(IStarterFolderService starterFolders)
    : IDomainEventConsumer<SpaceCreatedDomainEvent>
{
    public async Task ConsumeAsync(
        SpaceCreatedDomainEvent domainEvent,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        await starterFolders.CreateForSpaceAsync(domainEvent.SpaceId, cancellationToken);
    }
}
