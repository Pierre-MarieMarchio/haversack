using Haversack.Application.Features.Library.UseCases.Queries.GetDocument;
using Shouldly;
using Xunit;

namespace Haversack.Application.UnitTests.Features.Library.UseCases.Queries.GetDocument;

public sealed class GetDocumentQueryValidatorTests
{
    private readonly GetDocumentQueryValidator _validator = new();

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
    public async Task AnEmptyDocumentId_IsRefused() =>
        (await _validator.ValidateAsync(AWellFormedQuery() with { DocumentId = Guid.Empty }, TestToken))
            .IsValid.ShouldBeFalse();

    internal static GetDocumentQuery AWellFormedQuery() =>
        new(Guid.CreateVersion7(), Guid.CreateVersion7());
}
