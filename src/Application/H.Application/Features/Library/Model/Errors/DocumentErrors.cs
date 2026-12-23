using System.Globalization;
using Haversack.Application.Core.Common.Results;

namespace Haversack.Application.Features.Library.Model.Errors;

public static class DocumentErrors
{
    public static Error DocumentNotFound(Guid documentId) => Error.NotFound(
        "document.notFound",
        $"No document with id '{documentId}' was found.");

    public static Error TooLarge(int maxBytes) => Error.TooLarge(
        "document.tooLarge",
        string.Create(CultureInfo.InvariantCulture, $"The content of a document cannot exceed {maxBytes} bytes."));

    public static Error LimitReached(int limit) => Error.Conflict(
        "document.limitReached",
        string.Create(CultureInfo.InvariantCulture, $"This space has reached its limit of {limit} documents."));

    public static Error LimitBusy() => Error.Conflict(
        "document.limitBusy",
        "Another document is being created in this space. Try again in a moment.");
}
