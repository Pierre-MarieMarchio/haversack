namespace Haversack.Tools.Pm;

internal static class Cli
{
    private const string _dryRun = "--dry-run";

    public static int Run(IReadOnlyList<string> args, Context context)
    {
        // Written first, a dry run reads as such before its command's name: a rule that asks before a command
        // which writes, such as « pm create * » in .claude/settings.json, then leaves the preview alone.
        if (args.Count > 1 && args[0] == _dryRun)
        {
            args = [.. args.Skip(1), _dryRun];
        }

        if (args.Count == 0)
        {
            context.Error.Write(Overview());
            context.Error.WriteLine("pm: error: the following arguments are required: command");
            return Exit.WrongUsage;
        }

        if (args[0] is "--help" or "-h")
        {
            context.Out.Write(Overview());
            return Exit.Done;
        }

        var command = Commands.All.FirstOrDefault(c => c.Name == args[0]);
        if (command is null)
        {
            context.Error.Write(Overview());
            context.Error.WriteLine($"pm: error: invalid command: '{args[0]}'");
            return Exit.WrongUsage;
        }

        var tokens = args.Skip(1).ToList();
        if (tokens.Any(token => token is "--help" or "-h"))
        {
            context.Out.WriteLine(command.Syntax.Usage(command.Name));
            return Exit.Done;
        }

        try
        {
            return command.Run(new Call(command.Syntax.Parse(tokens), context));
        }
        catch (WrongUsageException wrong)
        {
            context.Error.WriteLine(command.Syntax.Usage(command.Name));
            context.Error.WriteLine($"pm {command.Name}: error: {wrong.Message}");
            return Exit.WrongUsage;
        }
        catch (RefusalException refusal)
        {
            context.Error.WriteLine($"pm: {refusal.Message}");
            return Exit.Refused;
        }
    }

    private static string Overview()
    {
        var width = Commands.All.Max(c => c.Name.Length);
        var lines = Commands.All.Select(c => $"  {c.Name.PadRight(width)}  {c.Summary}");
        return string.Join('\n', [
            "usage: dotnet cleanarch pm [--dry-run] <command> [--help]",
            "",
            "Reads and moves the tickets of Haversack on GitHub, through gh.",
            "",
            .. lines,
            "",
        ]);
    }
}
