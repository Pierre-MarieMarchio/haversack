namespace Haversack.Tools.Pm;

internal static class Commands
{
    internal static readonly IReadOnlyList<ICommand> All =
    [
        new CheckCommand(),
        new NextCommand(),
        new StatusCommand(),
        new StartCommand(),
        new CreateCommand(),
        new SetCommand(),
        new NoteCommand(),
        new ViewCommand(),
        new ShowCommand(),
        new BriefCommand(),
        new GateCommand(),
    ];
}
