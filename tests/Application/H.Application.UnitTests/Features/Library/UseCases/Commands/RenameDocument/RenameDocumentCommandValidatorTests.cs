using Haversack.Application.Features.Library.UseCases.Commands.RenameDocument;
using Shouldly;
using Xunit;

namespace Haversack.Application.UnitTests.Features.Library.UseCases.Commands.RenameDocument;

public sealed class RenameDocumentCommandValidatorTests
{
    private static readonly RenameDocumentCommandValidator _validator = new();

    private static CancellationToken TestToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AValidRenameDocumentCommand_IsAccepted() =>
        (await _validator.ValidateAsync(AWellFormedCommand(), TestToken)).IsValid.ShouldBeTrue();

    [Fact]
    public async Task ATitleOf500CharactersOnceTrimmed_IsAccepted() =>
        (await _validator.ValidateAsync(
            AWellFormedCommand() with { Title = $"  {new string('a', 500)}  " },
            TestToken)).IsValid.ShouldBeTrue();

    [Fact]
    public async Task NoTitleGiven_IsAccepted() =>
        (await _validator.ValidateAsync(AWellFormedCommand() with { HasTitle = false, Title = null }, TestToken))
            .IsValid.ShouldBeTrue();

    [Theory]
    [InlineData("", "A document title is required.")]
    [InlineData("   ", "A document title is required.")]
    [InlineData(null, "A document title is required.")]
    public async Task ABlankTitleGiven_IsRefused(string? title, string message) =>
        await ShouldBeRefusedAsync(title, message);

    [Fact]
    public async Task ATitleOf501Characters_IsRefused() =>
        await ShouldBeRefusedAsync(new string('a', 501), "A document title cannot exceed 500 characters.");

    [Fact]
    public async Task AnEmptySpaceId_IsRefused() =>
        (await _validator.ValidateAsync(AWellFormedCommand() with { SpaceId = Guid.Empty }, TestToken)).Errors
            .ShouldContain(error => error.PropertyName == nameof(RenameDocumentCommand.SpaceId));

    [Fact]
    public async Task AnEmptyDocumentId_IsRefused() =>
        (await _validator.ValidateAsync(AWellFormedCommand() with { DocumentId = Guid.Empty }, TestToken)).Errors
            .ShouldContain(error => error.PropertyName == nameof(RenameDocumentCommand.DocumentId));

    internal static RenameDocumentCommand AWellFormedCommand() =>
        new(Guid.CreateVersion7(), Guid.CreateVersion7(), HasTitle: true, "Beta");

    private static async Task ShouldBeRefusedAsync(string? title, string message) =>
        (await _validator.ValidateAsync(AWellFormedCommand() with { Title = title }, TestToken)).Errors
            .ShouldContain(error =>
                error.PropertyName == nameof(RenameDocumentCommand.Title) && error.ErrorMessage == message);
}
