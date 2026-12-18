using Haversack.Tools.Pm;
using Shouldly;
using Xunit;

namespace Haversack.Tools.Tests.Pm;

/// <summary>
/// How a real program is run: its input in UTF-8 without a byte order mark, and a refusal when it fails. Each case
/// runs git, which every platform this project builds on has, since the commands call it.
/// </summary>
public sealed class ProcessShellTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("pm-shell-").FullName;
    private readonly ProcessShell _shell;

    public ProcessShellTests() => _shell = new ProcessShell(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void TheInput_IsSentInUtf8_WithoutAByteOrderMark() =>
        _shell.Run("git", ["hash-object", "--stdin"], "é—").ShouldBe("7ed7d4a9047c461e7c626fdef378bea282ea7ea3", "the object id of the five bytes c3 a9 e2 80 94");

    [Fact]
    public void TheOutput_IsReadInUtf8_WithoutTheBlanksAtItsEnds() =>
        _shell.Run("git", ["-c", "pm.value=  é — x ", "config", "--get", "pm.value"]).ShouldBe("é — x");

    [Fact]
    public void AFailure_IsRefused_WithTheFirstFourWords_AndTheErrorOutput_RatherThanItsOutput()
    {
        _shell.Run("git", ["init", "--quiet"]);
        File.WriteAllText(Path.Combine(_folder, "tracked.txt"), "t\n");
        _shell.Run("git", ["add", "tracked.txt"]);

        var message = Should.Throw<RefusalException>(() => _shell.Run("git", ["ls-files", "--error-unmatch", "tracked.txt", "untracked.txt"])).Message;

        message.ShouldStartWith("git ls-files --error-unmatch tracked.txt failed: error: ");
        message.ShouldContain("'untracked.txt'");
    }

    [Fact]
    public void AFailureThatSaysNothingOnItsErrorOutput_IsRefused_WithItsOutput()
    {
        File.WriteAllText(Path.Combine(_folder, "a.txt"), "a\n");
        File.WriteAllText(Path.Combine(_folder, "b.txt"), "b\n");

        Should.Throw<RefusalException>(() => _shell.Run("git", ["diff", "--no-index", "--exit-code", "a.txt", "b.txt"]))
            .Message.ShouldStartWith("git diff --no-index --exit-code failed: diff --git a/a.txt b/b.txt");
    }

    [Fact]
    public void AProgramThatDoesNotExist_IsRefused() =>
        Should.Throw<RefusalException>(() => _shell.Run("no-such-program-for-pm", []))
            .Message.ShouldStartWith("no-such-program-for-pm did not start: ");
}
