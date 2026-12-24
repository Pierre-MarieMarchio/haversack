using Haversack.Application.Core.Common.Concurrency;
using Haversack.Application.Core.Common.Ports;
using Haversack.Application.Core.Common.Results;
using Haversack.Application.Features.Library.UseCases.Commands.RenameDocument;
using Haversack.Application.Features.Spaces.Ports.SpaceAccess;
using Haversack.Application.UnitTests.TestDoubles;
using Haversack.Domain.Core.Common.Primitives;
using Haversack.Domain.Features.Library.Model.Entities;
using Haversack.Domain.Features.Library.Model.ValueObjects;
using Haversack.Domain.Features.Library.Repositories;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Haversack.Application.UnitTests.Features.Library.UseCases.Commands.RenameDocument;

public sealed class RenameDocumentTests
{
    private const uint _storedVersion = 0;

    private static readonly UserId _callerId = UserId.Create(Guid.CreateVersion7());

    private readonly ISpaceAccess _spaceAccess = Substitute.For<ISpaceAccess>();
    private readonly IDocumentRepository _documents = Substitute.For<IDocumentRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();

    private static CancellationToken TestToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AMalformedCommand_NeverReachesTheHandler()
    {
        var malformed = RenameDocumentCommandValidatorTests.AWellFormedCommand() with { Title = " " };

        var result = await UseCase().Handle(malformed, TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Type.ShouldBe(ErrorType.Validation);
    }

    [Fact]
    public async Task AnAnonymousCaller_IsRefused()
    {
        var command = RenameDocumentCommandValidatorTests.AWellFormedCommand();

        var result = await UseCase(StubCurrentUser.Anonymous).Handle(command, TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Type.ShouldBe(ErrorType.Unauthorized);
        await NothingIsReadOrSavedAsync();
    }

    [Fact]
    public async Task ASpaceTheCallerHasNoAccessTo_IsNotFound_AndNothingIsRead()
    {
        var command = RenameDocumentCommandValidatorTests.AWellFormedCommand();
        _spaceAccess.FindAsync(_callerId, command.SpaceId, Arg.Any<CancellationToken>()).Returns((SpaceGrant?)null);

        var result = await UseCase().Handle(command, TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Code.ShouldBe("space.notFound");
        await NothingIsReadOrSavedAsync();
    }

    [Fact]
    public async Task ADocumentThatIsNotOfTheSpace_IsNotFound_AndNothingIsSaved()
    {
        var command = RenameDocumentCommandValidatorTests.AWellFormedCommand();
        GrantOwnership(command.SpaceId);

        var result = await UseCase().Handle(command, TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Code.ShouldBe("document.notFound");
        await NothingIsSavedAsync();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AVersionTheCallerDidNotRead_IsRefused_AndTheDocumentKeepsItsTitle(bool hasTitle)
    {
        var command = RenameDocumentCommandValidatorTests.AWellFormedCommand() with
        {
            HasTitle = hasTitle,
            Precondition = new VersionPrecondition([_storedVersion + 1]),
        };
        var document = ADocumentOf(command);

        var result = await UseCase().Handle(command, TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Code.ShouldBe("precondition.failed");
        document.Title.ShouldBe("Alpha");
        await NothingIsSavedAsync();
    }

    [Fact]
    public async Task TheTitleGiven_ReplacesThatOfTheDocument_AndIsSaved()
    {
        var command = RenameDocumentCommandValidatorTests.AWellFormedCommand() with
        {
            Precondition = new VersionPrecondition([_storedVersion]),
        };
        var document = ADocumentOf(command);

        var result = await UseCase().Handle(command, TestToken);

        result.Value.ShouldBe(document.Version);
        document.Title.ShouldBe("Beta");
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task NoTitleGiven_KeepsThatOfTheDocument_AndAnswersItsVersion()
    {
        var command = RenameDocumentCommandValidatorTests.AWellFormedCommand() with { HasTitle = false, Title = null };
        var document = ADocumentOf(command);

        var result = await UseCase().Handle(command, TestToken);

        result.Value.ShouldBe(document.Version);
        document.Title.ShouldBe("Alpha");
    }

    private Document ADocumentOf(RenameDocumentCommand command)
    {
        var document = Document.Create(command.SpaceId, FolderId.New(), "Alpha");
        GrantOwnership(command.SpaceId);
        _documents.GetAsync(command.SpaceId, command.DocumentId, Arg.Any<CancellationToken>()).Returns(document);

        return document;
    }

    private void GrantOwnership(Guid spaceId) =>
        _spaceAccess.FindAsync(_callerId, spaceId, Arg.Any<CancellationToken>()).Returns(new SpaceGrant(SpaceRole.Owner));

    private async Task NothingIsReadOrSavedAsync()
    {
        await _documents.DidNotReceive().GetAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>());
        await NothingIsSavedAsync();
    }

    private async Task NothingIsSavedAsync() =>
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());

    private ValidatedHandler<RenameDocumentCommand, Result<uint>> UseCase(StubCurrentUser? caller = null) =>
        new(
            new RenameDocumentCommandHandler(
                _spaceAccess,
                _documents,
                _unitOfWork,
                caller ?? StubCurrentUser.WithId(_callerId)).Handle,
            new RenameDocumentCommandValidator());
}
