using FluentValidation;
using Haversack.Application.Features.Library.Model.Policies;

namespace Haversack.Application.Features.Library.UseCases.Commands.CreateDocument;

public sealed class CreateDocumentCommandValidator : AbstractValidator<CreateDocumentCommand>
{
    public CreateDocumentCommandValidator()
    {
        RuleFor(command => command.SpaceId)
            .NotEmpty().WithMessage("A space id is required.");

        RuleFor(command => command.Title).IsADocumentTitle();
    }
}
