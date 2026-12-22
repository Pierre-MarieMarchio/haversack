namespace Haversack.DocsSite;

/// <summary>
/// An address is looked up among the files listed once, never turned into a path: CodeQL takes no prefix check for
/// a guard of a path built from a request.
/// </summary>
internal sealed class SiteFiles
{
    private const string _index = "index.html";

    private readonly Dictionary<string, string> _files = new(StringComparer.Ordinal);

    public SiteFiles(string root)
    {
        foreach (string file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
        {
            string address = Path.GetRelativePath(root, file).Replace(Path.DirectorySeparatorChar, '/');
            _files[address] = file;
            if (Path.GetFileName(file) == _index)
                _files[address[..^_index.Length].TrimEnd('/')] = file;
        }
    }

    public string? At(string urlPath) => _files.GetValueOrDefault(Uri.UnescapeDataString(urlPath).Trim('/'));
}
