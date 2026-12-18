using Haversack.Application.Common.Tagging;
using Haversack.Application.Core.Common.Concurrency;
using Haversack.Application.Core.Common.Ports;
using Haversack.Application.Core.Common.Results;
using Haversack.Application.Core.Common.Validation;
using Haversack.Application.Features.Files.Services;
using Haversack.Domain.Features.Files.Repositories;
using Mediator;

namespace Haversack.Application.Features.Files.UseCases.Commands.DeleteStoredFile;

public sealed record DeleteStoredFileCommand(Guid StoredFileId, VersionPrecondition? Precondition = null) : ICommand<Result>;

public sealed class DeleteStoredFileCommandHandler(
    IStoredFileService files,
    IStoredFileRepository repository,
    IUnitOfWork unitOfWork,
    ICacheStore cache,
    TimeProvider timeProvider) : ICommandHandler<DeleteStoredFileCommand, Result>
{
    public async ValueTask<Result> Handle(
        DeleteStoredFileCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var access = await files.LoadOwnedAsync(command.StoredFileId, command.Precondition, cancellationToken);

        if (access.IsFailure)
        {
            return access;
        }

        var storedFile = access.Value;

        var announcement = DomainGuard.Try(() => storedFile.Delete(timeProvider.GetUtcNow()));

        if (announcement.IsFailure)
        {
            return announcement;
        }

        repository.Remove(storedFile);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await cache.RemoveAsync(
            UsedTagsCache.KeyFor(UsedTagsCache.FileScope, storedFile.OwnerId),
            cancellationToken);

        return Result.Success();
    }
}
