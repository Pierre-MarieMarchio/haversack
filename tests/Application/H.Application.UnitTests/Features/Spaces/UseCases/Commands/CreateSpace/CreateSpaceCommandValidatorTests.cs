using Haversack.Application.Features.Spaces.UseCases.Commands.CreateSpace;
using Haversack.Domain.Features.Spaces.Model.Entities;
using Shouldly;
using Xunit;

namespace Haversack.Application.UnitTests.Features.Spaces.UseCases.Commands.CreateSpace;

public sealed class CreateSpaceCommandValidatorTests
{
    private static readonly CreateSpaceCommandValidator _validator = new();

    private static CancellationToken TestToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AValidCreateSpaceCommand_IsAccepted() =>
        (await _validator.ValidateAsync(AValidCommand(), TestToken)).IsValid.ShouldBeTrue();

    [Fact]
    public async Task NameAtTheLimitOnceTrimmed_IsAccepted() =>
        (await _validator.ValidateAsync(
            AValidCommand() with { Name = $"  {new string('a', Space.NameMaxLength)}  " },
            TestToken)).IsValid.ShouldBeTrue();

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task ACommandWithoutAName_IsRefused(string? name) =>
        (await _validator.ValidateAsync(AValidCommand() with { Name = name! }, TestToken)).Errors
            .ShouldContain(error => error.PropertyName == nameof(CreateSpaceCommand.Name));

    [Fact]
    public async Task NameOverTheLimit_IsRefused() =>
        (await _validator.ValidateAsync(AValidCommand() with { Name = new string('a', Space.NameMaxLength + 1) }, TestToken)).Errors
            .ShouldContain(error => error.PropertyName == nameof(CreateSpaceCommand.Name));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task NoDescription_IsAccepted(string? description) =>
        (await _validator.ValidateAsync(AValidCommand() with { Description = description }, TestToken))
            .IsValid.ShouldBeTrue();

    [Fact]
    public async Task DescriptionAtTheLimitOnceTrimmed_IsAccepted() =>
        (await _validator.ValidateAsync(
            AValidCommand() with { Description = $"  {new string('a', Space.DescriptionMaxLength)}  " },
            TestToken)).IsValid.ShouldBeTrue();

    [Fact]
    public async Task DescriptionOverTheLimit_IsRefused() =>
        (await _validator.ValidateAsync(AValidCommand() with { Description = new string('a', Space.DescriptionMaxLength + 1) }, TestToken)).Errors
            .ShouldContain(error => error.PropertyName == nameof(CreateSpaceCommand.Description));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task NoGameSystem_IsAccepted(string? gameSystem) =>
        (await _validator.ValidateAsync(AValidCommand() with { GameSystem = gameSystem }, TestToken))
            .IsValid.ShouldBeTrue();

    [Fact]
    public async Task GameSystemAtTheLimitOnceTrimmed_IsAccepted() =>
        (await _validator.ValidateAsync(
            AValidCommand() with { GameSystem = $"  {new string('a', Space.GameSystemMaxLength)}  " },
            TestToken)).IsValid.ShouldBeTrue();

    [Fact]
    public async Task GameSystemOverTheLimit_IsRefused() =>
        (await _validator.ValidateAsync(AValidCommand() with { GameSystem = new string('a', Space.GameSystemMaxLength + 1) }, TestToken)).Errors
            .ShouldContain(error => error.PropertyName == nameof(CreateSpaceCommand.GameSystem));

    [Theory]
    [InlineData("CAMPAIGN")]
    [InlineData("ONE_SHOT")]
    public async Task AKnownType_IsAccepted(string type) =>
        (await _validator.ValidateAsync(AValidCommand() with { Type = type }, TestToken)).IsValid.ShouldBeTrue();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("UNKNOWN")]
    [InlineData("PERSONAL")]
    public async Task ATypeThatCannotBeCreated_IsRefused(string? type) =>
        (await _validator.ValidateAsync(AValidCommand() with { Type = type! }, TestToken)).Errors
            .ShouldContain(error => error.PropertyName == nameof(CreateSpaceCommand.Type));

    private static CreateSpaceCommand AValidCommand() => new(
        "Alpha",
        "Some text",
        "Alpha",
        "CAMPAIGN");
}
