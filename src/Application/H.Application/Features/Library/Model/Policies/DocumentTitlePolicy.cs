using FluentValidation;
using Haversack.Domain.Features.Library.Model.Entities;

namespace Haversack.Application.Features.Library.Model.Policies;

public static class DocumentTitlePolicy
{
    public static IRuleBuilderOptions<T, string?> IsADocumentTitle<T>(this IRuleBuilderInitial<T, string?> rule)
    {
        ArgumentNullException.ThrowIfNull(rule);

        return rule
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("A document title is required.")
            .Must(value => value!.Trim().Length <= Document.TitleMaxLength)
            .WithMessage($"A document title cannot exceed {Document.TitleMaxLength} characters.");
    }
}
