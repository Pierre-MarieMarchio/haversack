using System.Text.Json.Nodes;
using Haversack.Tools.Pm;
using Shouldly;
using Xunit;
using static Haversack.Tools.Tests.Pm.Tickets;

namespace Haversack.Tools.Tests.Pm;

/// <summary>How the board and the issues read through <c>gh</c> become tickets.</summary>
public sealed class BoardTests
{
    private readonly FakeShell _shell = new();

    [Fact]
    public void ATicket_ReadFromGitHub_KeepsEveryField()
    {
        Ticket[] tickets =
        [
            Make(1).ClosedOn("2027-01-04T08:00:00Z", "2027-01-06T20:00:00Z") with { Rank = 0, Assigned = true, Size = "S" },
            InProgress(2) with { Rank = 1, Blockers = [9], Started = On("2027-01-10T09:30:00Z"), Labels = ["task", "hors-code"] },
            Make(3) with { Rank = 2, Epic = null, EpicTitle = null, Priority = null, Dropped = true, Open = false, Status = "Done", Closed = On("2027-01-11T00:00:00Z") },
        ];

        var board = Load(_shell.Holding(tickets));

        board.Tickets.Count.ShouldBe(tickets.Length);
        foreach (var (read, written) in board.Tickets.Zip(tickets))
        {
            read.ShouldMatch(written);
        }

        board.Id.ShouldBe("board");
        board.Fields.Keys.ShouldBe(BoardFixture.Fields.Keys, ignoreOrder: true);
        board.Fields["Taille"].Options.Select(o => o.Name).ShouldBe(["S", "M", "L"]);
        board.Views.ShouldContain(new Named(Rules.CurrentView, BoardFixture.CurrentView));
    }

    [Fact]
    public void ATicketOffTheBoard_HasNoCard_AndComesAfterEveryCard()
    {
        var off = Make(1) with { Card = null, Status = null, Priority = null };

        var board = Load(_shell.Holding(off, Make(2) with { Rank = 0 }, Make(3) with { Rank = 1 }));

        board.Tickets.Single(x => x.T == 1).ShouldMatch(off with { Rank = 2 });
    }

    [Fact]
    public void ADraft_AndAPullRequest_OnTheBoard_AreNoTickets()
    {
        JsonNode draft = new JsonObject { ["id"] = "draft", ["content"] = null };
        JsonNode pullRequest = new JsonObject { ["id"] = "pull", ["content"] = new JsonObject() };
        _shell
            .On(BoardFixture.Items, BoardFixture.ItemsAnswer([Make(2) with { Rank = 1 }], draft, pullRequest))
            .On(BoardFixture.Issues, BoardFixture.IssuesAnswer([Make(1) with { Card = null }, Make(2)]));

        var board = Load(_shell);

        board.Tickets.Select(x => (x.T, x.Card, x.Rank)).ShouldBe([(1, null, 1), (2, "card-2", 0)]);
    }

    [Fact]
    public void EveryPage_IsRead_FromTheCursorOfThePreviousOne()
    {
        _shell
            .On(BoardFixture.Items, BoardFixture.ItemsAnswer([Make(1), Make(2)]))
            .On(BoardFixture.Issues, BoardFixture.IssuesAnswer([Make(1)], next: "page-2"), asked: "\"c\":null")
            .On(BoardFixture.Issues, BoardFixture.IssuesAnswer([Make(2)]), asked: "\"c\":\"page-2\"");

        Load(_shell).Tickets.Select(x => x.T).ShouldBe([1, 2]);
        _shell.Calls.ShouldBe([BoardFixture.Items, BoardFixture.Issues, BoardFixture.Issues]);
    }

    [Fact]
    public void AGraphQLError_IsRefused_WithItsMessage()
    {
        _shell.On(BoardFixture.Items, """{"data":null,"errors":[{"message":"Could not resolve to a User."}]}""");

        Should.Throw<RefusalException>(() => Load(_shell)).Message.ShouldBe("Could not resolve to a User.");
    }

    private static Board Load(FakeShell shell) => Board.Load(new GitHub(shell));
}
