using Haversack.Application.Core.Common.Concurrency;
using Haversack.Application.Core.Common.Ports;
using Haversack.Application.Core.Common.Results;
using Haversack.Application.Core.Common.Validation;
using Haversack.Application.Features.Library.Model.Dtos;
using Haversack.Application.Features.Library.Model.Mapping;
using Haversack.Application.Features.Library.Services;
using Haversack.Application.Features.Spaces.Ports.SpaceAccess;
using Haversack.Domain.Features.Library.Model.Entities;
using Haversack.Domain.Features.Library.Repositories;
using Mediator;

namespace Haversack.Application.Features.Library.UseCases.Commands.CreateDocument;

public sealed record CreateDocumentCommand(
    Guid SpaceId,
    Guid? FolderId,
    string Title) : ICommand<Result<Versioned<DocumentDto>>>;

public sealed class CreateDocumentCommandHandler(
    ISpaceAccess spaceAccess,
    IDocumentPlacementService placement,
    IDocumentRepository repository,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser) : ICommandHandler<CreateDocumentCommand, Result<Versioned<DocumentDto>>>
{
    public async ValueTask<Result<Versioned<DocumentDto>>> Handle(
        CreateDocumentCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var userId = currentUser.RequireUserId();

        if (userId.IsFailure)
        {
            return userId.To<Versioned<DocumentDto>>();
        }

        var access = await spaceAccess.RequireGameMasterAsync(userId.Value, command.SpaceId, cancellationToken);

        if (access.IsFailure)
        {
            return access.To<Versioned<DocumentDto>>();
        }

        var folder = await placement.PlaceAsync(command.SpaceId, command.FolderId, cancellationToken);

        if (folder.IsFailure)
        {
            return folder.To<Versioned<DocumentDto>>();
        }

        var created = DomainGuard.Try(() => Document.Create(command.SpaceId, folder.Value, command.Title));

        if (created.IsFailure)
        {
            return created.To<Versioned<DocumentDto>>();
        }

        var document = created.Value;

        repository.Add(document);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return DocumentDtoMapping.Detail(document);
    }
}
