using Haversack.Application.Core.Common.Results;

namespace Haversack.Application.Features.Library.Model.Errors;

public static class FolderErrors
{
    public static Error FolderNotFound(Guid folderId) => Error.NotFound(
        "folder.notFound",
        $"No folder with id '{folderId}' was found.");
}
