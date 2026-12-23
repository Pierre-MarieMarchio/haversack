using FluentValidation;

namespace Haversack.Application.Features.Library.UseCases.Queries.ListDocuments;

public sealed class ListDocumentsQueryValidator : AbstractValidator<ListDocumentsQuery>
{
    public ListDocumentsQueryValidator()
    {
        RuleFor(query => query.SpaceId)
            .NotEmpty().WithMessage("A space id is required.");

        RuleFor(query => query.FolderId)
            .NotEmpty().WithMessage("A folder id is required.");
    }
}
