using Haversack.Application.Core.Common.Results;
using Haversack.Domain.Features.Library.Model.Entities;
using Haversack.Domain.Features.Library.Model.ValueObjects;

namespace Haversack.Application.Features.Library.Services;

public interface IDocumentRegistrationService
{
    Task<Result<Document>> RegisterAsync(
        Guid spaceId,
        FolderId folderId,
        string title,
        CancellationToken cancellationToken = default);
}
