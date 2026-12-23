using Haversack.Application.Core.Common.Results;
using Haversack.Application.Features.Library.Model.Errors;

namespace Haversack.Application.Features.Library.Model.Policies;

public static class SpaceDocumentLimitPolicy
{
    private const int _maxDocuments = 2000;

    public static Result EnsureRoomFor(int documents) =>
        documents >= _maxDocuments
            ? Result.Failure(DocumentErrors.LimitReached(_maxDocuments))
            : Result.Success();
}
