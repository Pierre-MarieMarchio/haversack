using Haversack.Tools.Pm;
using Shouldly;
using Xunit;

namespace Haversack.Tools.Tests.Pm;

/// <summary>What <see cref="GitHub"/> sends to <c>gh</c>, and what it refuses before sending anything.</summary>
public sealed class GitHubTests
{
    private static readonly Field _size = new("Taille", "size", [new Named("S", "size-s"), new Named("M", "size-m")]);

    private static readonly Board _board = new("board", new Dictionary<string, Field> { [_size.Name] = _size }, [], []);

    private readonly FakeShell _shell = new();

    [Fact]
    public void AnOptionTheFieldLacks_IsRefused_WithTheOptionsItHas()
    {
        Should.Throw<RefusalException>(() => new GitHub(_shell).SetField("board", "card", _size, "L"))
            .Message.ShouldBe("Taille has no L: one of S, M.");
        _shell.Calls.ShouldBeEmpty();
    }

    [Fact]
    public void AFieldTheBoardLacks_IsRefused()
    {
        _board.Field("Taille").ShouldBe(_size);
        Should.Throw<RefusalException>(() => _board.Field("Status")).Message.ShouldBe("the board has no field Status.");
    }

    [Fact]
    public void AKnownOption_IsSentByItsId()
    {
        _shell.On("gh api graphql updateProjectV2ItemFieldValue", """{"data":{}}""");

        new GitHub(_shell).SetField("board", "card", _size, "M");

        _shell.Inputs.Single()!.ShouldEndWith("""
            "variables":{"p":"board","i":"card","f":"size","o":"size-m"}}
            """);
    }

    [Fact]
    public void ARestCall_PostsOnlyWhenItHasABody()
    {
        _shell.On("gh api repos/Pierre-MarieMarchio/haversack/issues/1", """{"id":1}""")
            .On("gh api repos/Pierre-MarieMarchio/haversack/issues/1/x -X POST --input -", """{"id":2}""");
        var github = new GitHub(_shell);

        ((int)github.Rest("issues/1")["id"]!).ShouldBe(1);
        ((int)github.Rest("issues/1/x", new() { ["a"] = 1 })["id"]!).ShouldBe(2);
        _shell.Inputs.ShouldBe([null, """{"a":1}"""]);
    }
}
