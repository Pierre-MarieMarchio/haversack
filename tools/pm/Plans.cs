namespace Haversack.Tools.Pm;

/// <summary>
/// The folder of a ticket's brief and of its reports: <c>docs/plans/T&lt;n&gt;/</c> of the main working tree, which git
/// ignores. A worktree of the same repository has no copy of it, so every worktree finds this one folder.
/// </summary>
internal static class Plans
{
    public static string Folder(Call call, int t) => Path.Combine(MainTree(call), "docs", "plans", $"T{t}");

    public static string Brief(Call call, int t) => Path.Combine(Folder(call, t), "brief.md");

    /// <summary>The parent of the repository's common <c>.git</c> folder, the same from the main tree and from a worktree.</summary>
    private static string MainTree(Call call)
    {
        var common = call.Shell.Run("git", ["rev-parse", "--path-format=absolute", "--git-common-dir"]);
        return Path.GetFileName(common) == ".git" ? Path.GetDirectoryName(common)! : call.Root;
    }
}
