using Haversack.Application.Core.Common.Concurrency;
using Haversack.Application.Core.Common.Ports;
using Haversack.Application.Core.Common.Results;
using Haversack.Application.Core.Common.Validation;
using Haversack.Application.Features.Spaces.Model.Dtos;
using Haversack.Application.Features.Spaces.Model.Mapping;
using Haversack.Domain.Features.Spaces.Model.Entities;
using Haversack.Domain.Features.Spaces.Model.ValueObjects;
using Haversack.Domain.Features.Spaces.Repositories;
using Mediator;

namespace Haversack.Application.Features.Spaces.UseCases.Commands.CreateSpace;

public sealed record CreateSpaceCommand(
    string Name,
    string? Description,
    string? GameSystem,
    string Type) : ICommand<Result<Versioned<SpaceDto>>>;

public sealed class CreateSpaceCommandHandler(
    ISpaceRepository repository,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : ICommandHandler<CreateSpaceCommand, Result<Versioned<SpaceDto>>>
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

        var created = DomainGuard.Try(() => Space.Create(
            userId.Value,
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
