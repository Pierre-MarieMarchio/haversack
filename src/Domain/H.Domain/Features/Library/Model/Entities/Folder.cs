using Haversack.Domain.Core.Common.Exceptions;
using Haversack.Domain.Core.Common.Primitives;
using Haversack.Domain.Features.Library.Model.ValueObjects;

namespace Haversack.Domain.Features.Library.Model.Entities;

public sealed class Folder : AuditableAggregateRoot<FolderId>
{
    public const int NameMaxLength = 200;

    private Folder(
        FolderId id,
        Guid spaceId,
        string name,
        FolderOrigin? origin,
        int? order) : base(id)
    {
        SpaceId = spaceId;
        Name = name;
        Origin = origin;
        Order = order;
    }

    public Guid SpaceId { get; }

    public string Name { get; }

    public FolderOrigin? Origin { get; }

    public int? Order { get; }

    public static Folder CreateInitial(Guid spaceId, StarterFolder starter)
    {
        ArgumentNullException.ThrowIfNull(starter);

        return new(
            FolderId.New(),
            spaceId,
            RequireName(starter.Name),
            starter.Origin,
            starter.Order);
    }

    public static Folder Rehydrate(
        Guid id,
        Guid spaceId,
        string name,
        FolderOrigin? origin,
        int? order) =>
        new(
            FolderId.Create(id),
            spaceId,
            name,
            origin,
            order);

    private static string RequireName(string value)
    {
        string trimmed = value?.Trim() ?? string.Empty;

        if (trimmed.Length == 0)
        {
            throw new DomainException("A folder name is required.");
        }

        return trimmed.Length <= NameMaxLength
            ? trimmed
            : throw new DomainException($"A folder name cannot exceed {NameMaxLength} characters.");
    }
}
