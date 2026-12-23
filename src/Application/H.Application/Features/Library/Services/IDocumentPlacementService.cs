using Haversack.Application.Core.Common.Results;
using Haversack.Domain.Features.Library.Model.ValueObjects;

namespace Haversack.Application.Features.Library.Services;

public interface IDocumentPlacementService
{
    Task<Result<FolderId>> PlaceAsync(
        Guid spaceId,
        Guid? requestedFolderId,
        CancellationToken cancellationToken = default);
}
