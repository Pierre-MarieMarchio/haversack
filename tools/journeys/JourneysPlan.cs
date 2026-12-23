using System.Collections;
using System.Diagnostics;

namespace Haversack.Tools.Journeys;

/// <summary>A process the command starts: the variables it adds to the environment it inherits.</summary>
internal sealed record Step(string Program, IReadOnlyList<string> Arguments, string Folder, IReadOnlyDictionary<string, string> Environment)
{
    public override string ToString() => $"{Program} {string.Join(' ', Arguments)}";

    public ProcessStartInfo ToStartInfo()
    {
        var start = new ProcessStartInfo(Program) { WorkingDirectory = Folder };
        foreach (string argument in Arguments)
        {
            start.ArgumentList.Add(argument);
        }

        foreach (var (name, value) in Environment)
        {
            start.Environment[name] = value;
        }

        return start;
    }
}

/// <summary>
/// The steps of <c>dotnet cleanarch journeys</c> and their order, each on the journeys' stack, which
/// <see cref="SuiteStack"/> moves off the development stack.
/// </summary>
internal sealed class JourneysPlan
{
    // The project name `end-to-end` gives its stack, and the file it reads the stack's variables from.
    public const string StackProject = "haversack-end-to-end";
    public const string StackFile = ".env.example";
    public const string RaisedSignInLimit = "1000";
    public const string RaisedGlobalLimit = "10000";

    public JourneysPlan(string root, IReadOnlyDictionary<string, string> defined, IReadOnlyList<string> options)
    {
        var stack = new Dictionary<string, string>(SuiteStack.Environment(root, defined), StringComparer.Ordinal)
        {
            ["RATE_LIMITING_AUTHENTICATION_PERMIT_LIMIT"] = RaisedSignInLimit,
            ["RATE_LIMITING_GLOBAL_PERMIT_LIMIT"] = RaisedGlobalLimit,
        };

        Start = new("dotnet", ["cleanarch", "end-to-end", "--keep-stack", .. options], ".", stack);
        Play = new(
            "pnpm",
            ["--filter", "*browser-journeys", "journeys"],
            "src/Web",
            new Dictionary<string, string>(stack, StringComparer.Ordinal) { ["SMOKE_ENV_FILE"] = StackFile });
        Logs = Compose(stack, "logs", "--no-color", "--tail", "200");
        Remove = Compose(stack, "down", "--volumes");
    }

    public Step Start { get; }

    public Step Play { get; }

    public Step Logs { get; }

    public Step Remove { get; }

    /// <summary>Runs each step with <paramref name="run"/>, and answers the code of the first that failed.</summary>
    public int Run(Func<Step, int> run)
    {
        try
        {
            int started = run(Start);
            if (started != 0)
            {
                return started;
            }

            int played = run(Play);
            if (played != 0)
            {
                // `end-to-end` prints the stack's logs on its own failures only; a journey's trace shows an answer, not why.
                run(Logs);
            }

            return played;
        }
        finally
        {
            run(Remove);
        }
    }

    /// <summary>The variables <paramref name="environment"/> defines, as <see cref="System.Environment.GetEnvironmentVariables()"/> gives them.</summary>
    public static Dictionary<string, string> Defined(IDictionary environment) =>
        environment.Cast<DictionaryEntry>().ToDictionary(variable => (string)variable.Key, variable => variable.Value as string ?? "", StringComparer.Ordinal);

    private static Step Compose(IReadOnlyDictionary<string, string> stack, params string[] command) =>
        new("docker", ["compose", "--project-name", StackProject, "--env-file", StackFile, .. command], ".", stack);
}
