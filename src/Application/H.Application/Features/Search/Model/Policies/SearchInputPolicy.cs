using FluentValidation;
using Haversack.Application.Core.Common.Collections;
using Haversack.Application.Features.Search.Model.Dtos;

namespace Haversack.Application.Features.Search.Model.Policies;

public sealed class SearchInputPolicy : AbstractValidator<SearchQueryDto>
{
    public SearchInputPolicy()
    {
        RuleFor(query => query.Text)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("A text to search for is required.")
            .Must(text => text.Trim().Length <= SearchTerm.MaxLength)
            .WithMessage($"The searched text cannot exceed {SearchTerm.MaxLength} characters.")
            // PostgreSQL refuses it in any text.
            .Must(text => !text.Contains('\0', StringComparison.Ordinal))
            .WithMessage("The searched text cannot hold a null character.");
    }
}
