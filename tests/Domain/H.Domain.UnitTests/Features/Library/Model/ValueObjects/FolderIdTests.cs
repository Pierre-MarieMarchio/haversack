using Haversack.Domain.Core.Common.Exceptions;
using Haversack.Domain.Features.Library.Model.ValueObjects;
using Shouldly;
using Xunit;

namespace Haversack.Domain.UnitTests.Features.Library.Model.ValueObjects;

public sealed class FolderIdTests
{
    [Fact]
    public void Create_KeepsTheIdentifier()
    {
        var value = Guid.CreateVersion7();

        FolderId.Create(value).Value.ShouldBe(value);
    }

    [Fact]
    public void Create_RefusesAnEmptyIdentifier() =>
        Should.Throw<DomainException>(() => FolderId.Create(Guid.Empty));

    [Fact]
    public void New_GivesATimeOrderedIdentifier() => FolderId.New().Value.Version.ShouldBe(7);

    [Fact]
    public void Equality_IsDecidedByTheIdentifier()
    {
        var value = Guid.CreateVersion7();

        FolderId.Create(value).ShouldBe(FolderId.Create(value));
    }

    [Fact]
    public void ToString_IsTheIdentifierItself()
    {
        var value = Guid.CreateVersion7();

        FolderId.Create(value).ToString().ShouldBe(value.ToString());
    }
}
