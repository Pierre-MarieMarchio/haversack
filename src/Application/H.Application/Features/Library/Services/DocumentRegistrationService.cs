using Haversack.Application.Core.Common.Ports;
using Haversack.Application.Core.Common.Results;
using Haversack.Application.Core.Common.Validation;
using Haversack.Application.Features.Library.Model.Errors;
using Haversack.Application.Features.Library.Model.Policies;
using Haversack.Application.Features.Library.Ports.DocumentQueries;
using Haversack.Application.Features.Library.Ports.SpaceDocumentLock;
using Haversack.Domain.Features.Library.Model.Entities;
using Haversack.Domain.Features.Library.Model.ValueObjects;
using Haversack.Domain.Features.Library.Repositories;

namespace Haversack.Application.Features.Library.Services;

internal sealed class DocumentRegistrationService(
    IDocumentQueries documents,
    ISpaceDocumentLock documentLock,
    IDocumentRepository repository,
    IUnitOfWork unitOfWork) : IDocumentRegistrationService
{
    public async Task<Result<Document>> RegisterAsync(
        Guid spaceId,
        FolderId folderId,
        string title,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await documentLock.RunExclusivelyAsync(
                spaceId,
                token => RegisterWithinTheLimitAsync(spaceId, folderId, title, token),
                cancellationToken);
        }
        catch (SpaceDocumentLockTimeoutException)
        {
            return Result.Failure<Document>(DocumentErrors.LimitBusy());
        }
    }

    private async Task<Result<Document>> RegisterWithinTheLimitAsync(
        Guid spaceId,
        FolderId folderId,
        string title,
        CancellationToken cancellationToken)
    {
        var room = SpaceDocumentLimitPolicy.EnsureRoomFor(await documents.CountForSpaceAsync(spaceId, cancellationToken));

        if (room.IsFailure)
        {
            return room.To<Document>();
        }

        // Not before the lock: its work can be replayed, and an aggregate kept from a failed attempt has lost its events.
        var created = DomainGuard.Try(() => Document.Create(spaceId, folderId, title));

        if (created.IsFailure)
        {
            return created;
        }

        repository.Add(created.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return created;
    }
}
