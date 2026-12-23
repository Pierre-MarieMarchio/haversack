using FluentValidation;
using Haversack.Application.Features.Library.Model.Policies;
using Haversack.Domain.Features.Library.Model.Entities;
using Haversack.Domain.Features.Library.Model.ValueObjects;

namespace Haversack.Application.Features.Library.UseCases.Commands.SaveDocumentContent;

public sealed class SaveDocumentContentCommandValidator : AbstractValidator<SaveDocumentContentCommand>
{
    public SaveDocumentContentCommandValidator()
    {
        RuleFor(command => command.SpaceId)
            .NotEmpty().WithMessage("A space id is required.");

        RuleFor(command => command.DocumentId)
            .NotEmpty().WithMessage("A document id is required.");

        RuleFor(command => command.ContentFormat)
            .Equal(Document.CurrentContentFormat)
            .WithMessage($"The only known content format is {Document.CurrentContentFormat}.");

        RuleFor(command => command.Blocks)
            .Cascade(CascadeMode.Stop)
            .NotNull().WithMessage("The blocks of the document are required.")
            .Must(blocks => blocks.Count <= Document.MaxBlocks)
            .WithMessage($"A document cannot hold more than {Document.MaxBlocks} blocks.");

        // One error a block: over the limit, the answer would be many times the size of the body.
        RuleForEach(command => command.Blocks)
            .Must(IsAccepted).WithMessage("A block needs a known type and a content that its type admits.")
            .When(command => command.Blocks is { Count: <= Document.MaxBlocks });
    }

    private static bool IsAccepted(SaveDocumentContentBlock block) =>
        block.Content is { } content && BlockTypeNames.Find(block.Type) switch
        {
            BlockType.Text => TextBlockPolicy.Accepts(new BlockContent(content)),
            _ => false,
        };
}
