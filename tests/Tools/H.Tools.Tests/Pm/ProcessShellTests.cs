using Haversack.Tools.Pm;
using Shouldly;
using Xunit;

namespace Haversack.Tools.Tests.Pm;

/// <summary>How a real program is run: its input in UTF-8 without a byte order mark, and a refusal when it fails.</summary>
public sealed class ProcessShellTests
{
    private readonly ProcessShell _shell = new(Path.GetTempPath());

    [Fact]
    public void TheInput_IsSentInUtf8_WithoutAByteOrderMark() =>
        _shell.Run("od", ["-An", "-tx1"], "é—").ShouldBe("c3 a9 e2 80 94");

    [Fact]
    public void TheOutput_IsReadInUtf8_WithoutTheBlanksAtItsEnds() =>
        _shell.Run("printf", ["  é — x \n\n"]).ShouldBe("é — x");

    [Fact]
    public void AFailure_IsRefused_WithTheFirstFourWords_AndTheErrorOutput() =>
        Should.Throw<RefusalException>(() => _shell.Run("sh", ["-c", "echo out; echo wrong >&2; exit 3", "ignored", "too"]))
            .Message.ShouldBe("sh -c echo out; echo wrong >&2; exit 3 ignored failed: wrong");

    [Fact]
    public void AFailureThatSaysNothingOnItsErrorOutput_IsRefused_WithItsOutput() =>
        Should.Throw<RefusalException>(() => _shell.Run("sh", ["-c", "echo out; exit 1"]))
            .Message.ShouldBe("sh -c echo out; exit 1 failed: out");

    [Fact]
    public void AProgramThatDoesNotExist_IsRefused() =>
        Should.Throw<RefusalException>(() => _shell.Run("no-such-program-for-pm", []))
            .Message.ShouldStartWith("no-such-program-for-pm did not start: ");
}
