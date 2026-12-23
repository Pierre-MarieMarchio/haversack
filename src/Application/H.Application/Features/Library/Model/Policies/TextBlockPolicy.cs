using System.Text.Json;
using Haversack.Domain.Features.Library.Model.ValueObjects;

namespace Haversack.Application.Features.Library.Model.Policies;

public static class TextBlockPolicy
{
    private const int _maxListLevels = 5;

    private const string _type = "type";

    private const string _content = "content";

    private const string _attributes = "attrs";

    public static bool Accepts(BlockContent content)
    {
        ArgumentNullException.ThrowIfNull(content);

        using var json = JsonDocument.Parse(content.Json);

        return IsFilledArrayOf(json.RootElement, node => IsBlockNode(node, listLevel: 0));
    }

    private static bool IsBlockNode(JsonElement element, int listLevel)
    {
        var node = MembersOf(element);

        return TypeOf(node) switch
        {
            "paragraph" => HasOnly(node, _type, _content) && HoldsText(node),
            "heading" => HasOnly(node, _type, _attributes, _content) && HasAttribute(node, "level", 1, 2) && HoldsText(node),
            "bulletList" => HasOnly(node, _type, _content) && HoldsItems(node, listLevel + 1),
            "orderedList" => HasOnly(node, _type, _attributes, _content)
                && HasAttribute(node, "start", 1, int.MaxValue)
                && HoldsItems(node, listLevel + 1),
            _ => false,
        };
    }

    private static bool HoldsItems(Dictionary<string, JsonElement> list, int listLevel) =>
        listLevel <= _maxListLevels
        && list.TryGetValue(_content, out var items)
        && IsFilledArrayOf(items, item => IsListItem(item, listLevel));

    private static bool IsListItem(JsonElement element, int listLevel)
    {
        var node = MembersOf(element);

        return TypeOf(node) == "listItem"
            && HasOnly(node, _type, _content)
            && node.TryGetValue(_content, out var content)
            && IsFilledArrayOf(content, child => TypeOf(MembersOf(child)) != "heading" && IsBlockNode(child, listLevel))
            && TypeOf(MembersOf(content[0])) == "paragraph";
    }

    // An empty line has no content at all.
    private static bool HoldsText(Dictionary<string, JsonElement> node) =>
        !node.TryGetValue(_content, out var content) || IsArrayOf(content, IsText);

    private static bool IsText(JsonElement element)
    {
        var node = MembersOf(element);

        return TypeOf(node) == "text"
            && HasOnly(node, _type, "text", "marks")
            && node.TryGetValue("text", out var text)
            && StringOf(text) is { Length: > 0 } value
            && StorableText.Accepts(value)
            && (!node.TryGetValue("marks", out var marks) || AreMarks(marks));
    }

    private static bool AreMarks(JsonElement marks)
    {
        var found = new HashSet<string>(StringComparer.Ordinal);

        return IsArrayOf(marks, element =>
        {
            var mark = MembersOf(element);

            return HasOnly(mark, _type) && TypeOf(mark) is ("bold" or "italic") and var type && found.Add(type);
        });
    }

    private static bool HasAttribute(Dictionary<string, JsonElement> node, string name, int minimum, int maximum) =>
        node.TryGetValue(_attributes, out var element)
        && MembersOf(element) is { Count: 1 } attributes
        && attributes.TryGetValue(name, out var value)
        && value.ValueKind == JsonValueKind.Number
        && value.TryGetInt32(out int number)
        && number >= minimum
        && number <= maximum;

    private static bool IsArrayOf(JsonElement element, Func<JsonElement, bool> isExpected) =>
        element.ValueKind == JsonValueKind.Array && element.EnumerateArray().All(isExpected);

    private static bool IsFilledArrayOf(JsonElement element, Func<JsonElement, bool> isExpected) =>
        IsArrayOf(element, isExpected) && element.GetArrayLength() > 0;

    private static bool HasOnly(Dictionary<string, JsonElement> node, params string[] keys) =>
        node.Keys.All(keys.Contains);

    private static string? TypeOf(Dictionary<string, JsonElement> node) =>
        node.TryGetValue(_type, out var type) ? StringOf(type) : null;

    // Empty, which no rule accepts, for what is not an object or writes a key twice.
    private static Dictionary<string, JsonElement> MembersOf(JsonElement element)
    {
        var members = new Dictionary<string, JsonElement>(StringComparer.Ordinal);

        if (element.ValueKind != JsonValueKind.Object)
        {
            return members;
        }

        foreach (var property in element.EnumerateObject())
        {
            if (Decoded(() => property.Name) is not { } name || !members.TryAdd(name, property.Value))
            {
                return new(StringComparer.Ordinal);
            }
        }

        return members;
    }

    private static string? StringOf(JsonElement element) =>
        element.ValueKind == JsonValueKind.String ? Decoded(element.GetString) : null;

    // System.Text.Json throws, rather than return half a surrogate pair.
    private static string? Decoded(Func<string?> read)
    {
        try
        {
            return read();
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }
}
