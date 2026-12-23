using FluentValidation;

namespace Haversack.Application.Features.Library.UseCases.Queries.GetDocument;

public sealed class GetDocumentQueryValidator : AbstractValidator<GetDocumentQuery>
{
    public GetDocumentQueryValidator()
    {
        RuleFor(query => query.SpaceId)
            .NotEmpty().WithMessage("A space id is required.");

        RuleFor(query => query.DocumentId)
            .NotEmpty().WithMessage("A document id is required.");
    }
}
