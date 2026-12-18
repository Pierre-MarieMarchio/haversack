using Haversack.Tools.Pm;
using Microsoft.Extensions.Time.Testing;

namespace Haversack.Tools.Tests.Pm;

/// <summary>A repository folder of its own, a fake shell and a fixed clock: what a command runs against in a test.</summary>
internal sealed class Workspace(FakeShell shell) : IDisposable
{
    public Workspace()
        : this(new FakeShell())
    {
    }

    public static readonly DateTimeOffset Now = new(2027, 1, 20, 12, 0, 0, TimeSpan.Zero);

    public string Root { get; } = Directory.CreateTempSubdirectory("pm-").FullName;

    public FakeShell Shell => shell;

    public Answer Run(params string[] arguments)
    {
        var output = new StringWriter { NewLine = "\n" };
        var error = new StringWriter { NewLine = "\n" };
        var code = Cli.Run(arguments, new Context(Root, Shell, output, error, new FakeTimeProvider(Now)));
        return new Answer(code, output.ToString(), error.ToString());
    }

    public string Write(string path, string text)
    {
        var file = Path.Combine(Root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
        return file;
    }

    public void Dispose() => Directory.Delete(Root, recursive: true);
}

internal sealed record Answer(int Code, string Out, string Error);
