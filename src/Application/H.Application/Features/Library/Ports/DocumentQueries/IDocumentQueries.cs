using Haversack.Application.Core.Common.Concurrency;
using Haversack.Application.Features.Library.Model.Dtos;

namespace Haversack.Application.Features.Library.Ports.DocumentQueries;

public interface IDocumentQueries
{
    Task<Versioned<DocumentDto>?> GetAsync(
        Guid spaceId,
        Guid documentId,
        CancellationToken cancellationToken = default);
}
