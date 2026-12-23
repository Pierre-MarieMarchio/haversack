using System.Buffers;
using System.Text;

namespace Haversack.Domain.Features.Library.Model.ValueObjects;

public static class StorableText
{
    // PostgreSQL keeps neither U+0000 nor half a surrogate pair.
    public static bool Accepts(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var rest = text.AsSpan();

        while (!rest.IsEmpty)
        {
            if (Rune.DecodeFromUtf16(rest, out var rune, out int read) != OperationStatus.Done || rune.Value == 0)
            {
                return false;
            }

            rest = rest[read..];
        }

        return true;
    }
}
