using System.Globalization;
using System.Text.RegularExpressions;

namespace Haversack.Tools.Pm;

/// <summary>A ticket found by the number its title gives, <c>T&lt;n&gt;</c>.</summary>
internal static partial class Lookup
{
    public static Ticket Find(this IEnumerable<Ticket> tickets, string reference)
    {
        var wanted = WantedTicket().Match(reference.ToUpperInvariant());
        if (!wanted.Success)
        {
            throw new RefusalException($"{reference} is no ticket number: write T12.");
        }

        var digits = wanted.Groups[1].Value;
        var found = int.TryParse(digits, CultureInfo.InvariantCulture, out var number) ? tickets.FirstOrDefault(x => x.T == number) : null;
        return found ?? throw new RefusalException($"T{digits} does not exist.");
    }

    /// <summary><c>T&lt;n&gt; (#&lt;issue&gt;)</c>, or <c>#&lt;issue&gt;</c> for an issue without a number.</summary>
    public static string Short(this IEnumerable<Ticket> tickets, int number) =>
        tickets.FirstOrDefault(x => x.Number == number && x.T is not null) is { } found ? $"T{found.T} (#{number})" : $"#{number}";

    [GeneratedRegex(@"^T?(\d+)\z")]
    private static partial Regex WantedTicket();
}
