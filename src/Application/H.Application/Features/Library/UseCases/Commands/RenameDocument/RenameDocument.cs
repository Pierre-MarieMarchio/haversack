using Haversack.Application.Core.Common.Concurrency;
using Haversack.Application.Core.Common.Ports;
using Haversack.Application.Core.Common.Results;
using Haversack.Application.Features.Library.Model.Errors;
using Haversack.Application.Features.Spaces.Ports.SpaceAccess;
using Haversack.Domain.Features.Library.Repositories;
using Mediator;

namespace Haversack.Application.Features.Library.UseCases.Commands.RenameDocument;

public sealed record RenameDocumentCommand(
    Guid SpaceId,
    Guid DocumentId,
    bool HasTitle,
    string? Title,
    VersionPrecondition? Precondition = null) : ICommand<Result<uint>>;

public sealed class RenameDocumentCommandHandler(
    ISpaceAccess spaceAccess,
    IDocumentRepository documents,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser) : ICommandHandler<RenameDocumentCommand, Result<uint>>
{
    public async ValueTask<Result<uint>> Handle(
        RenameDocumentCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var userId = currentUser.RequireUserId();

        if (userId.IsFailure)
        {
            return userId.To<uint>();
        }

        var access = await spaceAccess.RequireGameMasterAsync(userId.Value, command.SpaceId, cancellationToken);

        if (access.IsFailure)
        {
            return access.To<uint>();
        }

        var document = await documents.GetAsync(command.SpaceId, command.DocumentId, cancellationToken);

        if (document is null)
        {
            return Result.Failure<uint>(DocumentErrors.DocumentNotFound(command.DocumentId));
        }

        if (command.Precondition is { } precondition && !precondition.IsSatisfiedBy(document.Version))
        {
            return Result.Failure<uint>(ConcurrencyErrors.PreconditionFailed);
        }

        if (command.HasTitle)
        {
            document.Rename(command.Title!);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return document.Version;
    }
}
