namespace Haversack.Tools.Pm;

/// <summary>One subcommand of <c>dotnet cleanarch pm</c>; <see cref="Commands.All"/> lists them.</summary>
internal interface ICommand
{
    string Name { get; }

    string Summary { get; }

    Syntax Syntax { get; }

    /// <returns>The exit code: <see cref="Exit.Done"/>, or <see cref="Exit.Problems"/> when the command found some.</returns>
    int Run(Call call);
}

internal static class Exit
{
    public const int Done = 0;
    public const int Problems = 1;
    public const int Refused = 1;
    public const int WrongUsage = 2;
}

/// <summary>What a command is given: its arguments, and the repository, the shell and the clock it works with.</summary>
internal sealed class Call(Arguments arguments, Context context)
{
    private Board? _board;

    public Arguments Arguments => arguments;

    public string Root => context.Root;

    public IShell Shell => context.Shell;

    public TextWriter Out => context.Out;

    public TimeProvider Clock => context.Clock;

    public GitHub GitHub { get; } = new(context.Shell);

    /// <summary>Loaded from GitHub on first use, so that a command which never reads it never calls <c>gh</c>.</summary>
    public Board Board => _board ??= Board.Load(GitHub);

    public void SetField(string card, string field, string value) => GitHub.SetField(Board.Id, card, Board.Field(field), value);
}

/// <summary>A command that will not do what it was asked: <c>pm: &lt;message&gt;</c> on the error output, exit code 1.</summary>
public sealed class RefusalException(string message) : Exception(message);

/// <summary>Arguments the command's syntax does not accept: exit code 2.</summary>
public sealed class WrongUsageException(string message) : Exception(message);
