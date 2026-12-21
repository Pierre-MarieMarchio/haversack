#!/usr/bin/env dotnet
#:property PublishAot=false
#:include journeys/**/*.cs
using System.Diagnostics;
using Haversack.Tools.Journeys;

// The built-in `end-to-end` runs the browser smoke and nothing after it, and the stack it starts keeps the
// sign-in rate limit of every other stack: ten a minute, which a handful of journeys exhausts, each test
// signing up an account of its own. It also publishes the development stack's ports, so it cannot run beside
// one. This command starts that stack with the limit raised and on ports of its own, keeps it for the
// journeys, then removes it whatever happened.

if (args.Any(argument => argument is "--help" or "-h"))
{
    Console.WriteLine("""
        dotnet cleanarch journeys [<end-to-end options>]

        Runs, in this order:
          - dotnet cleanarch end-to-end --keep-stack   with RATE_LIMITING_AUTHENTICATION_PERMIT_LIMIT raised,
                                                       each published port moved by 10000, the localhost
                                                       defaults naming one moved with it, and each fixed
                                                       subnet moved to the next block, for its stack
                                                       alone, but for a variable already defined; the
                                                       options given are passed on
          - pnpm --filter "*browser-journeys" journeys  in src/Web, against that stack, then the stack's
                                                       logs if a journey failed
          - docker compose down --volumes               on that stack, whatever happened before

        Exit codes: 0 green, otherwise the code of the first step that failed. Playwright keeps the
        report and the trace of each failed journey under src/Web/packages/browser-journeys/.
        """);
    return 0;
}

var defined = System.Environment.GetEnvironmentVariables().Keys.Cast<string>().ToHashSet(StringComparer.Ordinal);
var plan = new JourneysPlan(Directory.GetCurrentDirectory(), defined, args);

try
{
    var started = Run(plan.Start);
    if (started != 0)
    {
        return started;
    }

    var played = Run(plan.Play);
    if (played != 0)
    {
        // `end-to-end` prints the stack's logs on its own failures only; a journey's trace shows an answer, not why.
        Run(plan.Logs);
    }

    return played;
}
finally
{
    Run(plan.Remove);
}

static int Run(Step step)
{
    var start = new ProcessStartInfo(step.Program) { WorkingDirectory = step.Folder };
    foreach (var argument in step.Arguments)
    {
        start.ArgumentList.Add(argument);
    }

    foreach (var (name, value) in step.Environment)
    {
        start.Environment[name] = value;
    }

    Console.WriteLine($"journeys: {step}");
    using var process = Process.Start(start) ?? throw new InvalidOperationException($"{step.Program} did not start.");
    process.WaitForExit();
    return process.ExitCode;
}
