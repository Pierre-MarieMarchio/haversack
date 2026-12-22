using FluentValidation;

namespace Haversack.Application.Features.Spaces.UseCases.Queries.GetSpace;

public sealed class GetSpaceQueryValidator : AbstractValidator<GetSpaceQuery>
{
    public GetSpaceQueryValidator() =>
        RuleFor(query => query.SpaceId)
            .NotEmpty().WithMessage("A space id is required.");
}
