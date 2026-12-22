using FluentValidation;

namespace Haversack.Application.Features.Library.UseCases.Queries.ListFolders;

public sealed class ListFoldersQueryValidator : AbstractValidator<ListFoldersQuery>
{
    public ListFoldersQueryValidator()
    {
        RuleFor(query => query.SpaceId)
            .NotEmpty().WithMessage("A space id is required.");
    }
}
