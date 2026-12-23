using Haversack.Application.Core.Common.Concurrency;
using Haversack.Application.Core.Common.Ports;
using Haversack.Application.Core.Common.Results;
using Haversack.Application.Features.Library.Model.Dtos;
using Haversack.Application.Features.Library.Model.Errors;
using Haversack.Application.Features.Library.Ports.DocumentQueries;
using Haversack.Application.Features.Spaces.Ports.SpaceAccess;
using Mediator;

namespace Haversack.Application.Features.Library.UseCases.Queries.GetDocument;

public sealed record GetDocumentQuery(Guid SpaceId, Guid DocumentId) : IQuery<Result<Versioned<DocumentDto>>>;

public sealed class GetDocumentQueryHandler(
    ISpaceAccess spaceAccess,
    IDocumentQueries queries,
    ICurrentUser currentUser) : IQueryHandler<GetDocumentQuery, Result<Versioned<DocumentDto>>>
{
    public async ValueTask<Result<Versioned<DocumentDto>>> Handle(
        GetDocumentQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var userId = currentUser.RequireUserId();

        if (userId.IsFailure)
        {
            return userId.To<Versioned<DocumentDto>>();
        }

        var access = await spaceAccess.RequireGameMasterAsync(userId.Value, query.SpaceId, cancellationToken);

        if (access.IsFailure)
        {
            return access.To<Versioned<DocumentDto>>();
        }

        var found = await queries.GetAsync(query.SpaceId, query.DocumentId, cancellationToken);

        return found is null
            ? Result.Failure<Versioned<DocumentDto>>(DocumentErrors.DocumentNotFound(query.DocumentId))
            : found;
    }
}
