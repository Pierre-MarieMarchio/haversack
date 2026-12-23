using Haversack.Application.Features.Library.UseCases.Commands.SaveDocumentContent;
using Shouldly;
using Xunit;

namespace Haversack.Application.UnitTests.Features.Library.UseCases.Commands.SaveDocumentContent;

public sealed class SaveDocumentContentCommandValidatorTests
{
    private const string _paragraph = """[{"type":"paragraph","content":[{"type":"text","text":"Alpha"}]}]""";

    private const string _textType = "TEXT";

    private static readonly SaveDocumentContentCommandValidator _validator = new();

    private static CancellationToken TestToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AValidSaveDocumentContentCommand_IsAccepted() =>
        (await _validator.ValidateAsync(AWellFormedCommand(), TestToken)).IsValid.ShouldBeTrue();

    [Fact]
    public async Task NoBlockAtAll_IsAccepted() =>
        (await _validator.ValidateAsync(AWellFormedCommand() with { Blocks = [] }, TestToken)).IsValid.ShouldBeTrue();

    [Fact]
    public async Task AnEmptySpaceId_IsRefused() =>
        await ShouldBeRefusedOnAsync(
            AWellFormedCommand() with { SpaceId = Guid.Empty },
            nameof(SaveDocumentContentCommand.SpaceId));

    [Fact]
    public async Task AnEmptyDocumentId_IsRefused() =>
        await ShouldBeRefusedOnAsync(
            AWellFormedCommand() with { DocumentId = Guid.Empty },
            nameof(SaveDocumentContentCommand.DocumentId));

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public async Task AContentFormatOtherThanTheCurrentOne_IsRefused(int format) =>
        await ShouldBeRefusedOnAsync(
            AWellFormedCommand() with { ContentFormat = format },
            nameof(SaveDocumentContentCommand.ContentFormat));

    [Fact]
    public async Task NoListOfBlocks_IsRefused() =>
        await ShouldBeRefusedOnAsync(
            AWellFormedCommand() with { Blocks = null! },
            nameof(SaveDocumentContentCommand.Blocks));

    [Fact]
    public async Task AThousandBlocks_AreAccepted() =>
        (await _validator.ValidateAsync(AWellFormedCommand() with { Blocks = Blocks(1000) }, TestToken))
            .IsValid.ShouldBeTrue();

    [Fact]
    public async Task AThousandAndOneBlocks_AreRefused() =>
        await ShouldBeRefusedOnAsync(
            AWellFormedCommand() with { Blocks = Blocks(1001) },
            nameof(SaveDocumentContentCommand.Blocks));

    [Fact]
    public async Task AThousandRefusedBlocks_AreEachNamed() =>
        (await _validator.ValidateAsync(AWellFormedCommand() with { Blocks = RefusedBlocks(1000) }, TestToken))
            .Errors.Count.ShouldBe(1000);

    [Fact]
    public async Task OverAThousandBlocks_NoneIsChecked() =>
        (await _validator.ValidateAsync(AWellFormedCommand() with { Blocks = RefusedBlocks(1001) }, TestToken))
            .Errors.ShouldHaveSingleItem().PropertyName.ShouldBe(nameof(SaveDocumentContentCommand.Blocks));

    [Theory]
    [InlineData("IMAGE", _paragraph)]
    [InlineData("text", _paragraph)]
    [InlineData(null, _paragraph)]
    [InlineData("TEXT", null)]
    [InlineData("TEXT", "null")]
    [InlineData("TEXT", "[]")]
    [InlineData("TEXT", """[{"type":"image"}]""")]
    public async Task ABlockOfAnUnknownTypeOrRefusedContent_IsRefused(string? type, string? content) =>
        await ShouldBeRefusedOnAsync(
            AWellFormedCommand() with { Blocks = [new(_textType, _paragraph), new(type, content)] },
            "Blocks[1]");

    internal static SaveDocumentContentCommand AWellFormedCommand() =>
        new(Guid.CreateVersion7(), Guid.CreateVersion7(), 1, Blocks(1));

    private static SaveDocumentContentBlock[] Blocks(int count) =>
        [.. Enumerable.Repeat(new SaveDocumentContentBlock(_textType, _paragraph), count)];

    private static SaveDocumentContentBlock[] RefusedBlocks(int count) =>
        [.. Enumerable.Repeat(new SaveDocumentContentBlock(null, null), count)];

    private static async Task ShouldBeRefusedOnAsync(SaveDocumentContentCommand command, string property) =>
        (await _validator.ValidateAsync(command, TestToken)).Errors
            .ShouldContain(error => error.PropertyName == property);
}
