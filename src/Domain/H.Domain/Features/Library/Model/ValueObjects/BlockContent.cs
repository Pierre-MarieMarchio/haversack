using System.Text;

namespace Haversack.Domain.Features.Library.Model.ValueObjects;

public sealed record BlockContent(string Json)
{
    public int SizeInBytes => Encoding.UTF8.GetByteCount(Json);
}
