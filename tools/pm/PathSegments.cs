namespace Haversack.Tools.Pm;

/// <summary>
/// Orders paths folder by folder, so that <c>a/</c> comes before <c>a-b/</c>, whose '-' sorts before '/': <c>check</c>
/// lists the pages of a feature together, in the order of their folders, which a plain string order would interleave.
/// </summary>
internal sealed class PathSegments : IComparer<string>
{
    public static readonly PathSegments Comparer = new();

    public int Compare(string? x, string? y)
    {
        var left = Segments(x);
        var right = Segments(y);
        foreach (var (one, other) in left.Zip(right))
        {
            var order = string.CompareOrdinal(one, other);
            if (order != 0)
            {
                return order;
            }
        }

        return left.Length.CompareTo(right.Length);
    }

    private static readonly char[] _separators = ['/', '\\'];

    private static string[] Segments(string? path) => (path ?? "").Split(_separators);
}
