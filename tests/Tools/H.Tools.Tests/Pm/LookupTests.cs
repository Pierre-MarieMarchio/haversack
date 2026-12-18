using Haversack.Tools.Pm;
using Shouldly;
using Xunit;
using static Haversack.Tools.Tests.Pm.Tickets;

namespace Haversack.Tools.Tests.Pm;

/// <summary>A ticket found by its number <c>T&lt;n&gt;</c>, and how it is written short.</summary>
public sealed class LookupTests
{
    [Theory]
    [InlineData("T12", 12)]
    [InlineData("t12", 12)]
    [InlineData("12", 12)]
    public void ATicket_IsFoundByItsNumber(string reference, int t) =>
        new[] { Make(3), Make(12) }.Find(reference).T.ShouldBe(t);

    [Theory]
    [InlineData("T12x", "T12x is no ticket number: write T12.")]
    [InlineData("#12", "#12 is no ticket number: write T12.")]
    [InlineData("T13", "T13 does not exist.")]
    public void AWrongReference_IsRefused(string reference, string refusal) =>
        Should.Throw<RefusalException>(() => new[] { Make(12) }.Find(reference)).Message.ShouldBe(refusal);

    [Fact]
    public void AnIssue_IsWrittenShortByItsNumber_OrByItsIssueWithoutOne()
    {
        Ticket[] tickets = [Make(1), Make(2) with { T = null }];

        tickets.Short(9).ShouldBe("T1 (#9)");
        tickets.Short(10).ShouldBe("#10");
        tickets.Short(99).ShouldBe("#99");
    }
}
