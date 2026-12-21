namespace Haversack.Tools.Journeys;

/// <summary>A process the command starts: the variables it adds to the environment it inherits.</summary>
internal sealed record Step(string Program, IReadOnlyList<string> Arguments, string Folder, IReadOnlyDictionary<string, string> Environment)
{
    public override string ToString() => $"{Program} {string.Join(' ', Arguments)}";
}

/// <summary>
/// The steps of <c>dotnet cleanarch journeys</c>, each on the journeys' stack: <see cref="SuiteStack"/> moves it off
/// the development stack, but for a variable the environment already defines, which the caller chose.
/// </summary>
internal sealed class JourneysPlan
{
    // The project name `end-to-end` gives its stack, and the file it reads the stack's variables from.
    public const string StackProject = "haversack-end-to-end";
    public const string StackFile = ".env.example";
    public const string RaisedSignInLimit = "1000";

    private readonly Dictionary<string, string> _stack;
    private readonly IReadOnlyList<string> _options;

    public JourneysPlan(string root, IReadOnlySet<string> defined, IReadOnlyList<string> options)
    {
        _stack = SuiteStack.Environment(root)
            .Where(variable => !defined.Contains(variable.Key))
            .ToDictionary(StringComparer.Ordinal);
        _stack["RATE_LIMITING_AUTHENTICATION_PERMIT_LIMIT"] = RaisedSignInLimit;
        _options = options;
    }

    public Step Start => new("dotnet", ["cleanarch", "end-to-end", "--keep-stack", .. _options], ".", _stack);

    public Step Play => new(
        "pnpm",
        ["--filter", "*browser-journeys", "journeys"],
        "src/Web",
        new Dictionary<string, string>(_stack, StringComparer.Ordinal) { ["SMOKE_ENV_FILE"] = StackFile });

    public Step Logs => Compose("logs", "--no-color", "--tail", "200");

    public Step Remove => Compose("down", "--volumes");

    public IEnumerable<Step> Steps => [Start, Play, Logs, Remove];

    private Step Compose(params string[] command) =>
        new("docker", ["compose", "--project-name", StackProject, "--env-file", StackFile, .. command], ".", _stack);
}
