#:property PublishAot=false
using System.Diagnostics;

// The built-in `end-to-end` runs the browser smoke and nothing after it, and the stack it starts keeps the
// sign-in rate limit of every other stack: ten a minute, which a handful of journeys exhausts, each test
// signing up an account of its own. This command starts that stack with the limit raised, keeps it for the
// journeys, then removes it whatever happened.

// The project name `end-to-end` gives its stack, and the file it reads the stack's variables from.
const string StackProject = "haversack-end-to-end";
const string StackFile = ".env.example";
const string RaisedSignInLimit = "1000";

if (args.Any(argument => argument is "--help" or "-h"))
{
    Console.WriteLine("""
        dotnet cleanarch journeys [<end-to-end options>]

        Runs, in this order:
          - dotnet cleanarch end-to-end --keep-stack   with RATE_LIMITING_AUTHENTICATION_PERMIT_LIMIT raised
                                                       for its stack alone; the options given are passed on
          - pnpm --filter "*browser-journeys" journeys  in src/Web, against that stack, then the stack's
                                                       logs if a journey failed
          - docker compose down --volumes               on that stack, whatever happened before

        Exit codes: 0 green, otherwise the code of the first step that failed. Playwright keeps the
        report and the trace of each failed journey under src/Web/packages/browser-journeys/.
        """);
    return 0;
}

try
{
    var started = Run("dotnet", ["cleanarch", "end-to-end", "--keep-stack", .. args], ".", ("RATE_LIMITING_AUTHENTICATION_PERMIT_LIMIT", RaisedSignInLimit));
    if (started != 0)
    {
        return started;
    }

    var played = Run("pnpm", ["--filter", "*browser-journeys", "journeys"], "src/Web", ("SMOKE_ENV_FILE", StackFile));
    if (played != 0)
    {
        // `end-to-end` prints the stack's logs on its own failures only; a journey's trace shows an answer, not why.
        Run("docker", ["compose", "--project-name", StackProject, "--env-file", StackFile, "logs", "--no-color", "--tail", "200"], ".");
    }

    return played;
}
finally
{
    Run("docker", ["compose", "--project-name", StackProject, "--env-file", StackFile, "down", "--volumes"], ".");
}

static int Run(string program, string[] arguments, string folder, params (string Name, string Value)[] environment)
{
    var start = new ProcessStartInfo(program) { WorkingDirectory = folder };
    foreach (var argument in arguments)
    {
        start.ArgumentList.Add(argument);
    }

    foreach (var (name, value) in environment)
    {
        start.Environment[name] = value;
    }

    Console.WriteLine($"journeys: {program} {string.Join(' ', arguments)}");
    using var process = Process.Start(start) ?? throw new InvalidOperationException($"{program} did not start.");
    process.WaitForExit();
    return process.ExitCode;
}
