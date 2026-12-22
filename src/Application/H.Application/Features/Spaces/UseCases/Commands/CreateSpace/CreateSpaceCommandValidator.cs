using FluentValidation;
using Haversack.Domain.Features.Spaces.Model.Entities;
using Haversack.Domain.Features.Spaces.Model.ValueObjects;

namespace Haversack.Application.Features.Spaces.UseCases.Commands.CreateSpace;

public sealed class CreateSpaceCommandValidator : AbstractValidator<CreateSpaceCommand>
{
    public CreateSpaceCommandValidator()
    {
        RuleFor(command => command.Name)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("A space name is required.")
            .Must(value => value.Trim().Length <= Space.NameMaxLength)
            .WithMessage($"A space name cannot exceed {Space.NameMaxLength} characters.");

        RuleFor(command => command.Description)
            .Must(value => value!.Trim().Length <= Space.DescriptionMaxLength)
            .WithMessage($"A space description cannot exceed {Space.DescriptionMaxLength} characters.")
            .When(command => command.Description is not null);

        RuleFor(command => command.GameSystem)
            .Must(value => value!.Trim().Length <= Space.GameSystemMaxLength)
            .WithMessage($"A space game system cannot exceed {Space.GameSystemMaxLength} characters.")
            .When(command => command.GameSystem is not null);

        RuleFor(command => command.Type)
            .Must(value => SpaceTypeNames.Find(value) is not null)
            .WithMessage("A known space type is required.");
    }
}
