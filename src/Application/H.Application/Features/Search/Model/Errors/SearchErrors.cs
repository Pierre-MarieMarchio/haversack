using Haversack.Application.Core.Common.Results;
using Haversack.Application.Core.Common.Validation;

namespace Haversack.Application.Features.Search.Model.Errors;

public static class SearchErrors
{
    public static Error NothingLeftToCompare { get; } = ValidationError.ForField(
        "text",
        "Nothing is left of the text to compare with a title.");
}
