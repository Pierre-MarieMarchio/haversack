using Haversack.Application.Features.Library.UseCases.Commands.CreateDocument;
using Shouldly;
using Xunit;

namespace Haversack.Application.UnitTests.Features.Library.UseCases.Commands.CreateDocument;

public sealed class CreateDocumentCommandValidatorTests
{
    private static readonly CreateDocumentCommandValidator _validator = new();

    private static CancellationToken TestToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AValidCreateDocumentCommand_IsAccepted() =>
        (await _validator.ValidateAsync(AWellFormedCommand(), TestToken)).IsValid.ShouldBeTrue();

    [Fact]
    public async Task ATitleOf500CharactersOnceTrimmed_IsAccepted() =>
        (await _validator.ValidateAsync(
            AWellFormedCommand() with { Title = $"  {new string('a', 500)}  " },
            TestToken)).IsValid.ShouldBeTrue();

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task ACommandWithoutATitle_IsRefused(string? title) =>
        (await _validator.ValidateAsync(AWellFormedCommand() with { Title = title! }, TestToken)).Errors
            .ShouldContain(error => error.PropertyName == nameof(CreateDocumentCommand.Title));

    [Fact]
    public async Task ATitleOf501Characters_IsRefused() =>
        (await _validator.ValidateAsync(AWellFormedCommand() with { Title = new string('a', 501) }, TestToken)).Errors
            .ShouldContain(error => error.PropertyName == nameof(CreateDocumentCommand.Title));

    [Theory]
    [InlineData("", 1, "A document title is required.")]
    [InlineData("a", 501, "A document title cannot exceed 500 characters.")]
    public async Task ARefusedTitle_SaysWhy(string character, int times, string message)
    {
        string title = string.Concat(Enumerable.Repeat(character, times));

        var result = await _validator.ValidateAsync(AWellFormedCommand() with { Title = title }, TestToken);

        result.Errors.ShouldHaveSingleItem().ErrorMessage.ShouldBe(message);
    }

    [Fact]
    public async Task AnEmptySpaceId_IsRefused() =>
        (await _validator.ValidateAsync(AWellFormedCommand() with { SpaceId = Guid.Empty }, TestToken)).Errors
            .ShouldContain(error => error.PropertyName == nameof(CreateDocumentCommand.SpaceId));

    internal static CreateDocumentCommand AWellFormedCommand() =>
        new(Guid.CreateVersion7(), null, "Alpha");
}
