using Haversack.Application.Features.Library.UseCases.Queries.ListFolders;
using Shouldly;
using Xunit;

namespace Haversack.Application.UnitTests.Features.Library.UseCases.Queries.ListFolders;

public sealed class ListFoldersQueryValidatorTests
{
    private readonly ListFoldersQueryValidator _validator = new();

    private static CancellationToken TestToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AWellFormedQuery_PassesValidation() =>
        (await _validator.ValidateAsync(AWellFormedQuery(), TestToken))
            .IsValid.ShouldBeTrue();

    [Fact]
    public async Task AnEmptySpaceId_IsRefused() =>
        (await _validator.ValidateAsync(AWellFormedQuery() with { SpaceId = Guid.Empty }, TestToken))
            .IsValid.ShouldBeFalse();

    internal static ListFoldersQuery AWellFormedQuery() =>
        new(Guid.CreateVersion7());
}
