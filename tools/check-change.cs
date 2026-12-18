#:property PublishAot=false
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using static CheckChange;

// `dotnet cleanarch check` reads neither `src/Web`, nor the documentation indexes, nor the commands under
// `tools/`: this command runs, over what a change touched, the checks `CheckChange.ChecksFor` names, so that
// one line answers "is what I changed still green?" whatever the change holds. It runs nothing that needs
// Docker: `dotnet cleanarch verify` stays the gate.

const int ShownLines = 60;

if (args.Any(argument => argument is "--help" or "-h"))
{
    Console.WriteLine("""
        dotnet cleanarch check-change [--unattended]

        Runs, over the files that differ from origin/develop:
          - dotnet cleanarch docs-index --check       when a page under docs/ changed
          - the tests under tests/Tools               when a C# file under tools/, a file under tests/Tools/ or
                                                      .claude/, a page under docs/, an AGENTS.md or
                                                      CONTRIBUTING.md changed
          - dotnet cleanarch check                    whatever changed
          - dotnet cleanarch migrations add --check   when a file under src/, outside src/Web/, changed
          - dotnet cleanarch openapi --check          when one did, or a file of the web API client
          - pnpm check, in src/Web                    when a file under src/Web/ changed

        It runs no test that needs Docker, and says so when the change reaches them: the integration
        and end-to-end tests, the coverage and the audits are left to `dotnet cleanarch verify`.

        --unattended   for a tool that calls it by itself, at the end of a turn: does nothing when the
                       files are the ones it last judged, and exits 3 on a red it has not said yet, so
                       that the caller holds the turn on that code alone. Past three states of the
                       files that were red in a row, it exits 1 and the turn is no longer held.

        Exit codes: 0 green or nothing to check, 1 red, 2 wrong usage, 3 red to hold the turn on.
        The whole output of each check is under artifacts/check-change/.
        """);
    return Exit.Green;
}

if (args.FirstOrDefault(argument => argument != "--unattended") is { } unknown)
{
    Console.Error.WriteLine($"check-change: unknown argument '{unknown}'. Try --help.");
    return Exit.WrongUsage;
}

var unattended = args.Contains("--unattended");
var root = Git(Environment.CurrentDirectory, "rev-parse", "--show-toplevel").Trim();
var stateFolder = Path.Combine(root, "artifacts", "check-change");
var stateFile = new StateFile(Path.Combine(stateFolder, "state.txt"));
var branch = Git(root, "branch", "--show-current").Trim();
var state = stateFile.Read().On(branch);

var mergeBase = TryGit(root, "merge-base", "HEAD", "origin/develop")?.Trim();
if (mergeBase is null)
{
    Console.Error.WriteLine("check-change: origin/develop is unknown here, so only uncommitted files are read. Run `git fetch origin develop`.");
}

var changed = ChangedFiles(root, mergeBase);
if (changed.Count == 0)
{
    stateFile.Write(State.Fresh(branch));
    Console.WriteLine("check-change: no file differs from origin/develop, nothing to check.");
    return Exit.Green;
}

var before = Fingerprint(mergeBase, Marks(root, changed));
if (unattended && state.HasJudged(before))
{
    stateFile.Write(state.HandedOver());
    return Exit.Green;
}

Directory.CreateDirectory(stateFolder);
var failures = new List<string>();
foreach (var step in ChecksFor(changed))
{
    var watch = Stopwatch.StartNew();
    var (exitCode, lines) = Run(Path.Combine(root, step.Folder), step.Program, step.Arguments);
    var log = Path.Combine(stateFolder, step.Name + ".log");
    File.WriteAllLines(log, lines);
    var seconds = watch.Elapsed.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture);
    if (exitCode == 0)
    {
        Console.WriteLine($"ok   {step.Line} ({seconds} s)");
        continue;
    }

    failures.Add(step.Line);
    Console.WriteLine($"RED  {step.Line} ({seconds} s), exit code {exitCode}; the whole output is in {Path.GetRelativePath(root, log)}");
    foreach (var line in lines.TakeLast(ShownLines))
    {
        Console.WriteLine("     " + line);
    }
}

if (ReachesTestsThatNeedDocker(changed))
{
    Console.WriteLine("not run: the tests under tests/Integration and tests/EndToEnd, which need Docker and which this change reaches. `dotnet cleanarch verify` runs them.");
}

// `check` formats the files it reads: what is judged is the tree as the checks left it.
var after = Fingerprint(mergeBase, Marks(root, ChangedFiles(root, mergeBase)));
if (failures.Count == 0)
{
    stateFile.Write(state.AfterGreen(after));
    Console.WriteLine("check-change: green.");
    return Exit.Green;
}

var red = state.AfterRed(after);
stateFile.Write(red);
Console.WriteLine($"check-change: red: {string.Join("; ", failures)}.");
Console.WriteLine(red.Advice);
return red.ExitCode(unattended);

static List<string> ChangedFiles(string root, string? mergeBase)
{
    var tracked = Git(root, "diff", "--name-only", "-z", mergeBase ?? "HEAD");
    var untracked = Git(root, "ls-files", "--others", "--exclude-standard", "-z");
    return [.. (tracked + untracked).Split('\0', StringSplitOptions.RemoveEmptyEntries).Distinct().Order(StringComparer.Ordinal)];
}

static IEnumerable<(string File, string Mark)> Marks(string root, List<string> files)
    => files.Select(file => (file, ContentMark(Path.Combine(root, file))));

static string ContentMark(string path)
{
    if (new FileInfo(path).LinkTarget is { } target)
    {
        return "link to " + target;
    }

    return File.Exists(path) ? Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))) : "absent";
}

static (int ExitCode, List<string> Lines) Run(string folder, string program, IEnumerable<string> arguments)
{
    var start = new ProcessStartInfo(program, arguments)
    {
        WorkingDirectory = folder,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        Environment = { ["NO_COLOR"] = "1", ["FORCE_COLOR"] = "0" },
    };
    var lines = new List<string>();
    void Keep(string? line)
    {
        if (line is null)
        {
            return;
        }

        lock (lines)
        {
            lines.Add(line);
        }
    }

    try
    {
        using var process = Process.Start(start)!;
        process.OutputDataReceived += (_, received) => Keep(received.Data);
        process.ErrorDataReceived += (_, received) => Keep(received.Data);
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        process.WaitForExit();
        return (process.ExitCode, lines);
    }
    catch (System.ComponentModel.Win32Exception missing)
    {
        return (127, [$"'{program}' did not start: {missing.Message}"]);
    }
}

static string Git(string folder, params string[] arguments)
    => TryGit(folder, arguments) ?? throw new InvalidOperationException($"git {string.Join(' ', arguments)} failed in {folder}.");

static string? TryGit(string folder, params string[] arguments)
{
    var start = new ProcessStartInfo("git", arguments)
    {
        WorkingDirectory = folder,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
    };
    using var process = Process.Start(start)!;
    var output = process.StandardOutput.ReadToEnd();
    process.StandardError.ReadToEnd();
    process.WaitForExit();
    return process.ExitCode == 0 ? output : null;
}
internal static class CheckChange
{
    public static IEnumerable<Step> ChecksFor(IReadOnlyCollection<string> changed)
    {
        if (changed.Any(file => file.StartsWith("docs/", StringComparison.Ordinal)))
        {
            yield return new Step("docs-index", "", "dotnet", ["cleanarch", "docs-index", "--check"]);
        }

        if (changed.Any(IsToolOrItsTest))
        {
            yield return new Step("tools", "", "dotnet", ["test", "--project", "tests/Tools/H.Tools.Tests/Haversack.Tools.Tests.csproj"]);
        }

        yield return new Step("check", "", "dotnet", ["cleanarch", "check"]);

        var dotnetSourceChanged = changed.Any(IsDotnetSource);
        if (dotnetSourceChanged)
        {
            yield return new Step("migrations", "", "dotnet", ["cleanarch", "migrations", "add", "--check"]);
        }

        if (dotnetSourceChanged || changed.Any(file => file.StartsWith("src/Web/packages/api-client/", StringComparison.Ordinal)))
        {
            yield return new Step("openapi", "", "dotnet", ["cleanarch", "openapi", "--check"]);
        }

        if (changed.Any(file => file.StartsWith("src/Web/", StringComparison.Ordinal)))
        {
            yield return new Step("web", "src/Web", "pnpm", ["check"]);
        }
    }

    public static bool ReachesTestsThatNeedDocker(IReadOnlyCollection<string> changed)
        => changed.Any(file => IsDotnetSource(file)
            || file.StartsWith("tests/Integration/", StringComparison.Ordinal)
            || file.StartsWith("tests/EndToEnd/", StringComparison.Ordinal));

    /// <summary>The merge base is part of it: the same files on another base are another change.</summary>
    public static string Fingerprint(string? mergeBase, IEnumerable<(string File, string Mark)> files)
    {
        var text = new StringBuilder(mergeBase).Append('\n');
        foreach (var (file, mark) in files)
        {
            text.Append(file).Append('\0').Append(mark).Append('\n');
        }

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString())));
    }

    /// <summary>
    /// Nothing else builds the commands under tools/: their tests compile them. They also read the instructions that
    /// cite those commands, wherever PmCitationTests reads them, and the hook and settings of Claude Code, which
    /// `check` alone would leave unchecked.
    /// </summary>
    private static bool IsToolOrItsTest(string file)
        => (file.StartsWith("tools/", StringComparison.Ordinal) && file.EndsWith(".cs", StringComparison.Ordinal))
            || file.StartsWith("tests/Tools/", StringComparison.Ordinal)
            || file.StartsWith(".claude/", StringComparison.Ordinal)
            || (file.StartsWith("docs/", StringComparison.Ordinal) && file.EndsWith(".md", StringComparison.Ordinal))
            || file is "CONTRIBUTING.md"
            || Path.GetFileName(file) == "AGENTS.md";

    private static bool IsDotnetSource(string file)
        => file.StartsWith("src/", StringComparison.Ordinal) && !file.StartsWith("src/Web/", StringComparison.Ordinal);

    internal static class Exit
    {
        public const int Green = 0;
        public const int Red = 1;
        public const int WrongUsage = 2;
        public const int RedToHoldTheTurnOn = 3;
    }

    internal sealed record Step(string Name, string Folder, string Program, string[] Arguments)
    {
        public string Line => $"{Program} {string.Join(' ', Arguments)}";
    }

    /// <summary>What was last judged on a branch, and how many of its states in a row were red.</summary>
    internal sealed record State(string Branch, string? Green, string? Red, int Reds)
    {
        private const int _redsBeforeLettingGo = 3;

        public string Advice => Reds < _redsBeforeLettingGo
            ? "Fix the cause, or say what stays red and why; run `dotnet cleanarch check-change` again after a fix."
            : $"Red after {Reds} different states of the files in a row. Do not try another fix: tell the owner what fails, what you tried and what you believe the cause is.";

        public static State Fresh(string branch) => new(branch, null, null, 0);

        public State On(string branch) => branch == Branch ? this : Fresh(branch);

        public bool HasJudged(string fingerprint) => fingerprint == Green || fingerprint == Red;

        /// <summary>A turn that ends on files already judged leaves them to the owner: what follows is a new count.</summary>
        public State HandedOver() => this with { Reds = 0 };

        public State AfterGreen(string fingerprint) => new(Branch, fingerprint, null, 0);

        public State AfterRed(string fingerprint) => this with { Red = fingerprint, Reds = fingerprint == Red ? Reds : Reds + 1 };

        public int ExitCode(bool unattended)
            => unattended && Reds <= _redsBeforeLettingGo ? Exit.RedToHoldTheTurnOn : Exit.Red;
    }

    internal sealed class StateFile(string path)
    {
        public State Read()
        {
            if (!File.Exists(path))
            {
                return State.Fresh("");
            }

            var values = File.ReadAllLines(path)
                .Select(line => line.Split(' ', 2))
                .Where(parts => parts.Length == 2)
                .ToDictionary(parts => parts[0], parts => parts[1]);
            return new State(
                values.GetValueOrDefault("branch", ""),
                values.GetValueOrDefault("green"),
                values.GetValueOrDefault("red"),
                int.TryParse(values.GetValueOrDefault("reds"), CultureInfo.InvariantCulture, out var reds) ? reds : 0);
        }

        public void Write(State state)
        {
            (string Key, string? Value)[] values =
            [
                ("branch", state.Branch),
                ("green", state.Green),
                ("red", state.Red),
                ("reds", state.Reds.ToString(CultureInfo.InvariantCulture)),
            ];
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllLines(path, values.Where(pair => !string.IsNullOrEmpty(pair.Value)).Select(pair => $"{pair.Key} {pair.Value}"));
        }
    }
}
