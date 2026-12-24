using FluentValidation;
using Haversack.Application.Features.Library.Model.Policies;

namespace Haversack.Application.Features.Library.UseCases.Commands.RenameDocument;

public sealed class RenameDocumentCommandValidator : AbstractValidator<RenameDocumentCommand>
{
    public RenameDocumentCommandValidator()
    {
        RuleFor(command => command.SpaceId)
            .NotEmpty().WithMessage("A space id is required.");

        RuleFor(command => command.DocumentId)
            .NotEmpty().WithMessage("A document id is required.");

        RuleFor(command => command.Title)
            .IsADocumentTitle()
            .When(command => command.HasTitle);
    }
}
