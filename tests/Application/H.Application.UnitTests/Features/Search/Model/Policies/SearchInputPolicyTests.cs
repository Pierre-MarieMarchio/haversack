using Haversack.Application.Features.Search.Model.Dtos;
using Haversack.Application.Features.Search.Model.Policies;
using Shouldly;
using Xunit;

namespace Haversack.Application.UnitTests.Features.Search.Model.Policies;

public sealed class SearchInputPolicyTests
{
    private readonly SearchInputPolicy _policy = new();

    private static CancellationToken TestToken => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("a")]
    [InlineData("  10 %  ")]
    public async Task AText_IsAccepted(string text) =>
        (await _policy.ValidateAsync(new SearchQueryDto(text), TestToken)).IsValid.ShouldBeTrue();

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\u00A0\t")]
    public async Task ABlankText_IsRefused(string text) =>
        (await _policy.ValidateAsync(new SearchQueryDto(text), TestToken)).IsValid.ShouldBeFalse();

    [Fact]
    public async Task ANullText_IsRefusedOnce() =>
        (await _policy.ValidateAsync(new SearchQueryDto(null!), TestToken)).Errors.ShouldHaveSingleItem();

    [Fact]
    public async Task AHundredCharacters_AreAccepted_WhateverTheSpacesAroundThem()
    {
        var query = new SearchQueryDto($"  {new string('a', 100)}  ");

        (await _policy.ValidateAsync(query, TestToken)).IsValid.ShouldBeTrue();
    }

    [Fact]
    public async Task AHundredAndOneCharacters_AreRefused_WithoutBeingRepeated()
    {
        string text = new('a', 101);

        var validation = await _policy.ValidateAsync(new SearchQueryDto(text), TestToken);

        validation.Errors.ShouldHaveSingleItem().ErrorMessage.ShouldNotContain(text);
    }

    [Fact]
    public async Task ANullCharacter_IsRefused() =>
        (await _policy.ValidateAsync(new SearchQueryDto("a\0b"), TestToken)).IsValid.ShouldBeFalse();
}
