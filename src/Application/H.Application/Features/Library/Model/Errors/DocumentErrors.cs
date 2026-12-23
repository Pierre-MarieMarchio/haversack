using Haversack.Application.Core.Common.Results;

namespace Haversack.Application.Features.Library.Model.Errors;

public static class DocumentErrors
{
    public static Error DocumentNotFound(Guid documentId) => Error.NotFound(
        "document.notFound",
        $"No document with id '{documentId}' was found.");
}
