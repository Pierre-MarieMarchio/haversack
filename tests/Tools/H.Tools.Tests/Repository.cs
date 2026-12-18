namespace Haversack.Tools.Tests;

/// <summary>The clone these tests run in, found above their build output whatever folder they start from.</summary>
internal static class Repository
{
    public static readonly string Root = Locate();

    private static string Locate()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, "Haversack.slnx")))
            {
                return folder.FullName;
            }
        }

        throw new InvalidOperationException("No folder above the tests holds Haversack.slnx.");
    }
}
