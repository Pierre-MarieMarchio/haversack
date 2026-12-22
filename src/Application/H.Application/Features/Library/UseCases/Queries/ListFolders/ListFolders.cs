using Haversack.Application.Core.Common.Ports;
using Haversack.Application.Core.Common.Results;
using Haversack.Application.Features.Library.Model.Dtos;
using Haversack.Application.Features.Library.Ports.FolderQueries;
using Haversack.Application.Features.Spaces.Ports.SpaceAccess;
using Mediator;

namespace Haversack.Application.Features.Library.UseCases.Queries.ListFolders;

public sealed record ListFoldersQuery(Guid SpaceId) : IQuery<Result<IReadOnlyList<FolderDto>>>;

public sealed class ListFoldersQueryHandler(
    ISpaceAccess spaceAccess,
    IFolderQueries queries,
    ICurrentUser currentUser) : IQueryHandler<ListFoldersQuery, Result<IReadOnlyList<FolderDto>>>
{
    public async ValueTask<Result<IReadOnlyList<FolderDto>>> Handle(
        ListFoldersQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var userId = currentUser.RequireUserId();

        if (userId.IsFailure)
        {
            return userId.To<IReadOnlyList<FolderDto>>();
        }

        var access = await spaceAccess.RequireGameMasterAsync(userId.Value, query.SpaceId, cancellationToken);

        if (access.IsFailure)
        {
            return access.To<IReadOnlyList<FolderDto>>();
        }

        return Result.Success(await queries.GetForSpaceAsync(query.SpaceId, cancellationToken));
    }
}
