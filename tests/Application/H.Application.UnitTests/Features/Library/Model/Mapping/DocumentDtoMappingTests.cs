using Haversack.Application.Features.Library.Model.Dtos;
using Haversack.Application.Features.Library.Model.Mapping;
using Haversack.Domain.Features.Library.Model.Entities;
using Haversack.Domain.Features.Library.Model.ValueObjects;
using Shouldly;
using Xunit;

namespace Haversack.Application.UnitTests.Features.Library.Model.Mapping;

public sealed class DocumentDtoMappingTests
{
    [Fact]
    public void TheDetailOfADocument_CarriesItsContentFormatAndItsBlocksInOrder()
    {
        var document = Document.Rehydrate(
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            "Alpha",
            Visibility.GmOnly,
            7,
            [ABlock("[1]"), ABlock("[2]")]);

        var detail = DocumentDtoMapping.Detail(document).Value;

        detail.ContentFormat.ShouldBe(7);
        detail.Blocks.ShouldBe([new DocumentBlockDto(BlockType.Text, "[1]"), new DocumentBlockDto(BlockType.Text, "[2]")]);
    }

    private static DocumentBlock ABlock(string json) => new(BlockType.Text, new BlockContent(json));
}
