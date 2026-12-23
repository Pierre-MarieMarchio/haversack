#!/usr/bin/env dotnet
#:property PublishAot=false
#:include journeys/**/*.cs
using System.Diagnostics;
using Haversack.Tools.Journeys;

// The built-in `end-to-end` runs the browser smoke and nothing after it, and the stack it starts keeps the
// rate limits of every other stack, per address and minute: ten sign-ins, which a handful of journeys
// exhausts, each test signing up an account of its own, and 300 requests, which a full run of them comes
// close to. It also publishes the development stack's ports, so it cannot run beside one. This command starts
// that stack with both limits raised and on ports of its own, keeps it for the journeys, then removes it
// whatever happened.

if (args.Any(argument => argument is "--help" or "-h"))
{
    Console.WriteLine("""
        dotnet cleanarch journeys [<end-to-end options>]

        Runs, in this order:
          - dotnet cleanarch end-to-end --keep-stack   with RATE_LIMITING_AUTHENTICATION_PERMIT_LIMIT and
                                                       RATE_LIMITING_GLOBAL_PERMIT_LIMIT raised, each
                                                       published port moved by 10000, the localhost
                                                       defaults naming one moved with it, and each fixed
                                                       subnet moved to the next block, for its stack
                                                       alone; a port or a subnet already defined is left
                                                       as it is; the options given are passed on
          - pnpm --filter "*browser-journeys" journeys  in src/Web, against that stack, then the stack's
                                                       logs if a journey failed
          - docker compose down --volumes               on that stack, whatever happened before

        Exit codes: 0 green, otherwise the code of the first step that failed. Playwright keeps the
        report and the trace of each failed journey under src/Web/packages/browser-journeys/.
        """);
    return 0;
}

return new JourneysPlan(Directory.GetCurrentDirectory(), JourneysPlan.Defined(Environment.GetEnvironmentVariables()), args).Run(Run);

static int Run(Step step)
{
    Console.WriteLine($"journeys: {step}");
    using var process = Process.Start(step.ToStartInfo()) ?? throw new InvalidOperationException($"{step.Program} did not start.");
    process.WaitForExit();
    return process.ExitCode;
}
