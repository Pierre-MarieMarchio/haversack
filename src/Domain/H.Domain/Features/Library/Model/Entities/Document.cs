using Haversack.Domain.Core.Common.Exceptions;
using Haversack.Domain.Core.Common.Primitives;
using Haversack.Domain.Features.Library.Model.ValueObjects;

namespace Haversack.Domain.Features.Library.Model.Entities;

public sealed class Document : AuditableAggregateRoot<DocumentId>
{
    public const int TitleMaxLength = 500;

    public const int MaxBlocks = 1000;

    public const int ContentMaxBytes = 1024 * 1024;

    public const int CurrentContentFormat = 1;

    private Document(
        DocumentId id,
        Guid spaceId,
        FolderId folderId,
        string title,
        Visibility visibility,
        int contentFormat,
        IReadOnlyList<DocumentBlock> blocks) : base(id)
    {
        ArgumentNullException.ThrowIfNull(folderId);

        SpaceId = spaceId;
        FolderId = folderId;
        Title = title;
        Visibility = visibility;
        ContentFormat = contentFormat;
        Blocks = blocks;
    }

    public Guid SpaceId { get; }

    public FolderId FolderId { get; }

    public string Title { get; private set; }

    public Visibility Visibility { get; }

    public int ContentFormat { get; }

    public IReadOnlyList<DocumentBlock> Blocks { get; private set; }

    public static Document Create(Guid spaceId, FolderId folderId, string title) =>
        new(
            DocumentId.New(),
            spaceId,
            folderId,
            RequireTitle(title),
            Visibility.GmOnly,
            CurrentContentFormat,
            []);

    public static Document Rehydrate(
        Guid id,
        Guid spaceId,
        Guid folderId,
        string title,
        Visibility visibility,
        int contentFormat,
        IEnumerable<DocumentBlock> blocks) =>
        new(
            DocumentId.Create(id),
            spaceId,
            FolderId.Create(folderId),
            title,
            visibility,
            contentFormat,
            [.. blocks]);

    public void Rename(string title) => Title = RequireTitle(title);

    public void ReplaceBlocks(IReadOnlyList<DocumentBlock> blocks)
    {
        ArgumentNullException.ThrowIfNull(blocks);

        if (blocks.Count > MaxBlocks)
        {
            throw new DomainException($"A document cannot hold more than {MaxBlocks} blocks.");
        }

        if (!DocumentBlock.FitInOneDocument(blocks))
        {
            throw new DomainException($"The content of a document cannot exceed {ContentMaxBytes} bytes.");
        }

        Blocks = [.. blocks];
    }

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
