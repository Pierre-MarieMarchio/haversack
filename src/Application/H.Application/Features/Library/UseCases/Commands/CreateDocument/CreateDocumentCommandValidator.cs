using FluentValidation;
using Haversack.Domain.Features.Library.Model.Entities;

namespace Haversack.Application.Features.Library.UseCases.Commands.CreateDocument;

public sealed class CreateDocumentCommandValidator : AbstractValidator<CreateDocumentCommand>
{
    public CreateDocumentCommandValidator()
    {
        RuleFor(command => command.SpaceId)
            .NotEmpty().WithMessage("A space id is required.");

        RuleFor(command => command.Title)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("A document title is required.")
            .Must(value => value.Trim().Length <= Document.TitleMaxLength)
            .WithMessage($"A document title cannot exceed {Document.TitleMaxLength} characters.");
    }
}
