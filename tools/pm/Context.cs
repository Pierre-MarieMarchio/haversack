namespace Haversack.Tools.Pm;

internal sealed record Context(string Root, IShell Shell, TextWriter Out, TextWriter Error, TimeProvider Clock)
{
    /// <summary>
    /// The repository is the parent of <c>tools/</c>, whatever folder the command is started from, as it was for the
    /// script this command replaced.
    /// </summary>
    public static Context ForToolsFolder(string tools)
    {
        var root = Directory.GetParent(tools)!.FullName;
        return new Context(root, new ProcessShell(root), Console.Out, Console.Error, TimeProvider.System);
    }
}
