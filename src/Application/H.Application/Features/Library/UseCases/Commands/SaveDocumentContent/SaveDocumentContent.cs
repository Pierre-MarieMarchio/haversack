using Haversack.Application.Core.Common.Concurrency;
using Haversack.Application.Core.Common.Ports;
using Haversack.Application.Core.Common.Results;
using Haversack.Application.Core.Common.Validation;
using Haversack.Application.Features.Library.Model.Errors;
using Haversack.Application.Features.Spaces.Ports.SpaceAccess;
using Haversack.Domain.Features.Library.Model.Entities;
using Haversack.Domain.Features.Library.Model.ValueObjects;
using Haversack.Domain.Features.Library.Repositories;
using Mediator;

namespace Haversack.Application.Features.Library.UseCases.Commands.SaveDocumentContent;

public sealed record SaveDocumentContentCommand(
    Guid SpaceId,
    Guid DocumentId,
    int ContentFormat,
    IReadOnlyList<SaveDocumentContentBlock> Blocks,
    VersionPrecondition? Precondition = null) : ICommand<Result<uint>>;

public sealed class SaveDocumentContentCommandHandler(
    ISpaceAccess spaceAccess,
    IDocumentRepository documents,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser) : ICommandHandler<SaveDocumentContentCommand, Result<uint>>
{
    public async ValueTask<Result<uint>> Handle(
        SaveDocumentContentCommand command,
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

        DocumentBlock[] blocks = [.. command.Blocks.Select(ToBlock)];

        // Asked before ReplaceBlocks, whose refusal would answer 409.
        if (!DocumentBlock.FitInOneDocument(blocks))
        {
            return Result.Failure<uint>(DocumentErrors.TooLarge(Document.ContentMaxBytes));
        }

        var replacement = DomainGuard.Try(() => document.ReplaceBlocks(blocks));

        if (replacement.IsFailure)
        {
            return replacement.To<uint>();
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return document.Version;
    }

    private static DocumentBlock ToBlock(SaveDocumentContentBlock block) =>
        new(BlockTypeNames.Parse(block.Type!), new BlockContent(block.Content!));
}
