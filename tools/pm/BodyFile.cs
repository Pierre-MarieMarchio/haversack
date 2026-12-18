namespace Haversack.Tools.Pm;

internal static class BodyFile
{
    public static string Read(string path)
    {
        try
        {
            return File.ReadAllText(path);
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException)
        {
            throw new RefusalException($"{path} cannot be read: {unreadable.Message}");
        }
    }
}
