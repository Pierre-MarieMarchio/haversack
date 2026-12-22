using Haversack.Domain.Core.Common.Abstractions;
using Haversack.Domain.Core.Common.Exceptions;
using Haversack.Domain.Core.Common.Primitives;
using Haversack.Domain.Features.Spaces.Model.Events;
using Haversack.Domain.Features.Spaces.Model.ValueObjects;

namespace Haversack.Domain.Features.Spaces.Model.Entities;

public sealed class Space : AuditableAggregateRoot<Guid>, IOwnedAggregate
{
    public const int NameMaxLength = 100;

    public const int DescriptionMaxLength = 1_000;

    public const int GameSystemMaxLength = 100;

    private Space(
        Guid id,
        UserId ownerId,
        SpaceType type,
        SpaceContent content) : base(id)
    {
        ArgumentNullException.ThrowIfNull(ownerId);
        ArgumentNullException.ThrowIfNull(content);

        OwnerId = ownerId;
        Name = content.Name;
        Description = content.Description;
        GameSystem = content.GameSystem;
        Type = type;
    }

    public UserId OwnerId { get; }

    public string Name { get; }

    public string? Description { get; }

    public string? GameSystem { get; }

    public SpaceType Type { get; }

    public static Space Create(
        UserId ownerId,
        SpaceType type,
        SpaceContent content,
        DateTimeOffset now)
    {
        var space = new Space(
            Guid.CreateVersion7(),
            ownerId,
            type,
            Checked(content));
        space.RaiseDomainEvent(new SpaceCreatedDomainEvent(space.Id, now));

        return space;
    }

    public static Space Rehydrate(
        Guid id,
        UserId ownerId,
        SpaceType type,
        SpaceContent content)
    {
        if (id == Guid.Empty)
        {
            throw new DomainException("A stored space must have an id.");
        }

        return new(
            id,
            ownerId,
            type,
            content);
    }

    private static SpaceContent Checked(SpaceContent content)
    {
        ArgumentNullException.ThrowIfNull(content);

        return new(
            RequireName(content.Name),
            OptionalText(content.Description, DescriptionMaxLength, "description"),
            OptionalText(content.GameSystem, GameSystemMaxLength, "game system"));
    }

    private static string RequireName(string value)
    {
        string trimmed = value?.Trim() ?? string.Empty;

        if (trimmed.Length == 0)
        {
            throw new DomainException("A space name is required.");
        }

        return trimmed.Length <= NameMaxLength
            ? trimmed
            : throw new DomainException($"A space name cannot exceed {NameMaxLength} characters.");
    }

    private static string? OptionalText(string? value, int maxLength, string field)
    {
        string trimmed = value?.Trim() ?? string.Empty;

        if (trimmed.Length == 0)
        {
            return null;
        }

        return trimmed.Length <= maxLength
            ? trimmed
            : throw new DomainException($"A space {field} cannot exceed {maxLength} characters.");
    }
}
