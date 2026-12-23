using Haversack.Domain.Core.Common.Exceptions;
using Haversack.Domain.Core.Common.Primitives;
using Haversack.Domain.Features.Library.Model.ValueObjects;

namespace Haversack.Domain.Features.Library.Model.Entities;

public sealed class Document : AuditableAggregateRoot<DocumentId>
{
    public const int TitleMaxLength = 500;

    private Document(
        DocumentId id,
        Guid spaceId,
        FolderId folderId,
        string title,
        Visibility visibility) : base(id)
    {
        ArgumentNullException.ThrowIfNull(folderId);

        SpaceId = spaceId;
        FolderId = folderId;
        Title = title;
        Visibility = visibility;
    }

    public Guid SpaceId { get; }

    public FolderId FolderId { get; }

    public string Title { get; }

    public Visibility Visibility { get; }

    public static Document Create(Guid spaceId, FolderId folderId, string title) =>
        new(
            DocumentId.New(),
            spaceId,
            folderId,
            RequireTitle(title),
            Visibility.GmOnly);

    public static Document Rehydrate(
        Guid id,
        Guid spaceId,
        Guid folderId,
        string title,
        Visibility visibility) =>
        new(
            DocumentId.Create(id),
            spaceId,
            FolderId.Create(folderId),
            title,
            visibility);

    private static string RequireTitle(string value)
    {
        string trimmed = value?.Trim() ?? string.Empty;

        if (trimmed.Length == 0)
        {
            throw new DomainException("A document title is required.");
        }

        return trimmed.Length <= TitleMaxLength
            ? trimmed
            : throw new DomainException($"A document title cannot exceed {TitleMaxLength} characters.");
    }
}
