using Haversack.Application.Core.Common.Concurrency;
using Haversack.Application.Core.Common.Ports;
using Haversack.Application.Core.Common.Results;
using Haversack.Application.Core.Common.Validation;
using Haversack.Application.Features.Spaces.Configuration.Options;
using Haversack.Application.Features.Spaces.Model.Dtos;
using Haversack.Application.Features.Spaces.Model.Errors;
using Haversack.Application.Features.Spaces.Model.Mapping;
using Haversack.Application.Features.Spaces.Model.Policies;
using Haversack.Application.Features.Spaces.Ports.SpaceLimitLock;
using Haversack.Application.Features.Spaces.Ports.SpaceUsageQueries;
using Haversack.Domain.Core.Common.Primitives;
using Haversack.Domain.Features.Spaces.Model.Entities;
using Haversack.Domain.Features.Spaces.Model.ValueObjects;
using Haversack.Domain.Features.Spaces.Repositories;
using Mediator;
using Microsoft.Extensions.Options;

namespace Haversack.Application.Features.Spaces.UseCases.Commands.CreateSpace;

public sealed record CreateSpaceCommand(
    string Name,
    string? Description,
    string? GameSystem,
    string Type) : ICommand<Result<Versioned<SpaceDto>>>;

public sealed class CreateSpaceCommandHandler(
    ISpaceRepository repository,
    ISpaceUsageQueries usageQueries,
    ISpaceLimitLock limitLock,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    IOptions<SpacesOptions> options) : ICommandHandler<CreateSpaceCommand, Result<Versioned<SpaceDto>>>
{
    public async ValueTask<Result<Versioned<SpaceDto>>> Handle(
        CreateSpaceCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var userId = currentUser.RequireUserId();

        if (userId.IsFailure)
        {
            return userId.To<Versioned<SpaceDto>>();
        }

        try
        {
            return await limitLock.RunExclusivelyAsync(
                userId.Value,
                token => CreateWithinTheLimitAsync(userId.Value, command, token),
                cancellationToken);
        }
        catch (SpaceLimitLockTimeoutException)
        {
            return Result.Failure<Versioned<SpaceDto>>(SpaceErrors.LimitBusy());
        }
    }

    private async Task<Result<Versioned<SpaceDto>>> CreateWithinTheLimitAsync(
        UserId owner,
        CreateSpaceCommand command,
        CancellationToken cancellationToken)
    {
        int active = await usageQueries.CountActiveForOwnerAsync(owner, cancellationToken);
        var room = SpaceLimitPolicy.EnsureRoomFor(active, options.Value.MaxActiveSpaces);

        if (room.IsFailure)
        {
            return room.To<Versioned<SpaceDto>>();
        }

        // Created here and not before the lock: a retried attempt would save an aggregate whose event is gone.
        var created = DomainGuard.Try(() => Space.Create(
            owner,
            SpaceTypeNames.Parse(command.Type),
            new SpaceContent(command.Name, command.Description, command.GameSystem),
            timeProvider.GetUtcNow()));

        if (created.IsFailure)
        {
            return created.To<Versioned<SpaceDto>>();
        }

        var space = created.Value;

        repository.Add(space);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return SpaceDtoMapping.Detail(space);
    }
}
