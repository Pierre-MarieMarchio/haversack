using System.Globalization;
using System.Text.RegularExpressions;

namespace Haversack.Tools.Pm;

/// <summary>A ticket found by the number its title gives, <c>T&lt;n&gt;</c>.</summary>
internal static partial class Lookup
{
    public static Ticket Find(this IEnumerable<Ticket> tickets, string reference)
    {
        var number = Number(reference);
        return tickets.FirstOrDefault(x => x.T == number) ?? throw new RefusalException($"T{number} does not exist.");
    }

    /// <summary>The number of <c>T12</c>, <c>t12</c> or <c>12</c>, read without the board.</summary>
    public static int Number(string reference)
    {
        var wanted = WantedTicket().Match(reference.ToUpperInvariant());
        return wanted.Success && int.TryParse(wanted.Groups[1].Value, CultureInfo.InvariantCulture, out var number)
            ? number
            : throw new RefusalException($"{reference} is no ticket number: write T12.");
    }

    /// <summary><c>T&lt;n&gt; (#&lt;issue&gt;)</c>, or <c>#&lt;issue&gt;</c> for an issue without a number.</summary>
    public static string Short(this IEnumerable<Ticket> tickets, int number) =>
        tickets.FirstOrDefault(x => x.Number == number && x.T is not null) is { } found ? $"T{found.T} (#{number})" : $"#{number}";

    [GeneratedRegex(@"^T?(\d+)\z")]
    private static partial Regex WantedTicket();
}
