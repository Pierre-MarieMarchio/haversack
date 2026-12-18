using System.Globalization;

namespace Haversack.Tools.Pm;

internal static class Epics
{
    /// <summary>The number of an epic, or « none » when no open ticket has one.</summary>
    public static string Number(int? epic) => epic?.ToString(CultureInfo.InvariantCulture) ?? "none";
}
