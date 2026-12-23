using Haversack.Api.Features.Library.Contracts.Responses;
using Haversack.Application.Core.Common.Results;
using Haversack.Application.Features.Library.Model.Dtos;

namespace Haversack.Api.Features.Library.Contracts.Mapping;

internal static class FolderResponseMapping
{
    public static Result<FoldersResponse> ToFoldersResponse(Result<IReadOnlyList<FolderDto>> result) =>
        result.Map(folders => new FoldersResponse([.. folders.Select(ToResponse)]));

    private static FolderResponse ToResponse(FolderDto folder) =>
        new(folder.Id, folder.Name, folder.IsUnsorted, folder.DocumentCount);
}
