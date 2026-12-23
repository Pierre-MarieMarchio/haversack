using Haversack.Application.Features.Library.UseCases.Queries.ListDocuments;
using Shouldly;
using Xunit;

namespace Haversack.Application.UnitTests.Features.Library.UseCases.Queries.ListDocuments;

public sealed class ListDocumentsQueryValidatorTests
{
    private readonly ListDocumentsQueryValidator _validator = new();

    private static CancellationToken TestToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AWellFormedQuery_PassesValidation() =>
        (await _validator.ValidateAsync(AWellFormedQuery(), TestToken))
            .IsValid.ShouldBeTrue();

    [Fact]
    public async Task AnEmptySpaceId_IsRefused() =>
        (await _validator.ValidateAsync(AWellFormedQuery() with { SpaceId = Guid.Empty }, TestToken))
            .IsValid.ShouldBeFalse();

    [Fact]
    public async Task AnEmptyFolderId_IsRefused() =>
        (await _validator.ValidateAsync(AWellFormedQuery() with { FolderId = Guid.Empty }, TestToken))
            .IsValid.ShouldBeFalse();

    internal static ListDocumentsQuery AWellFormedQuery() =>
        new(Guid.CreateVersion7(), Guid.CreateVersion7(), null, null, null, null, null);
}
