using System.Data.Common;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Haversack.Api.Features.Library.Contracts.Requests;
using Haversack.Api.Features.Library.Contracts.Responses;
using Haversack.Api.Features.Spaces.Contracts.Requests;
using Haversack.Api.Features.Spaces.Contracts.Responses;
using Haversack.Api.IntegrationTests.Infrastructure;
using Haversack.Application.Core.Common.Ports;
using Haversack.Domain.Features.Library.Model.Entities;
using Haversack.Domain.Features.Library.Model.ValueObjects;
using Haversack.Domain.Features.Library.Repositories;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace Haversack.Api.IntegrationTests.Features.Library;

public sealed class DocumentContentTests(ApiFixture fixture) : IntegrationTestBase(fixture)
{
    private const string _spacesRoute = "/api/v1/spaces";

    [Fact]
    public async Task ANewDocument_IsAnsweredWithTheFirstContentFormatAndNoBlock()
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceAsync(client);

        var created = await CreateDocumentAsync(client, spaceId);
        var (read, _) = await ReadAsync(client, spaceId, created.Id);

        created.ContentFormat.ShouldBe(1);
        created.Blocks.ShouldBeEmpty();
        read.ContentFormat.ShouldBe(1);
        read.Blocks.ShouldBeEmpty();
    }

    [Fact]
    public async Task TheBlocksOfADocument_AreReadInTheOrderTheyWereLastSaved()
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceAsync(client);
        var documentId = (await CreateDocumentAsync(client, spaceId)).Id;
        string[] first = [Paragraph("Alpha"), Paragraph("Beta"), Paragraph("Gamma")];
        string[] second = [Paragraph("Gamma"), NestedList(5), Paragraph("Alpha"), Paragraph("Delta")];
        string[] third = [Paragraph("Beta")];

        foreach (string[] contents in new[] { first, second, third, [] })
        {
            await SaveBlocksAsync(spaceId, documentId, contents);

            var (read, _) = await ReadAsync(client, spaceId, documentId);

            read.Blocks.Select(block => block.Type).ShouldAllBe(type => type == "TEXT");
            read.Blocks.Count.ShouldBe(contents.Length);
            read.Blocks.Zip(contents).ShouldAllBe(pair => SameJson(pair.First.Content.GetRawText(), pair.Second));
            var loaded = await LoadBlocksAsync(spaceId, documentId);
            loaded.Count.ShouldBe(contents.Length);
            loaded.Zip(contents).ShouldAllBe(pair => SameJson(pair.First.Content.Json, pair.Second));
        }
    }

    [Fact]
    public async Task ChangingOneBlock_MovesTheVersionAndTheDateOfTheDocument()
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceAsync(client);
        var documentId = (await CreateDocumentAsync(client, spaceId)).Id;
        await SaveBlocksAsync(spaceId, documentId, Paragraph("Alpha"), Paragraph("Beta"));
        var (before, versionBefore) = await ReadAsync(client, spaceId, documentId);
        Clock.Advance(TimeSpan.FromMinutes(1));

        await SaveBlocksAsync(spaceId, documentId, Paragraph("Alpha"), Paragraph("Gamma"));
        var (after, versionAfter) = await ReadAsync(client, spaceId, documentId);

        versionAfter.ShouldNotBe(versionBefore);
        after.LastModifiedAt.ShouldBe(Clock.GetUtcNow());
        after.LastModifiedAt.ShouldNotBe(before.LastModifiedAt);
    }

    [Fact]
    public async Task ADocumentLoadedAndSavedUnchanged_KeepsItsVersionAndItsDate()
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceAsync(client);
        var documentId = (await CreateDocumentAsync(client, spaceId)).Id;
        await SaveBlocksAsync(spaceId, documentId, Paragraph("Alpha"), Paragraph("Beta"));
        var (before, versionBefore) = await ReadAsync(client, spaceId, documentId);
        Clock.Advance(TimeSpan.FromMinutes(1));

        await using (var scope = Fixture.Factory.Services.CreateAsyncScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<IDocumentRepository>();
            var document = (await repository.GetAsync(spaceId, documentId, TestToken)).ShouldNotBeNull();
            document.ReplaceBlocks(document.Blocks);
            await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(TestToken);
        }

        var (after, versionAfter) = await ReadAsync(client, spaceId, documentId);
        versionAfter.ShouldBe(versionBefore);
        after.LastModifiedAt.ShouldBe(before.LastModifiedAt);
    }

    [Fact]
    public async Task TheSameContentWrittenAnotherWay_KeepsTheVersionAndTheDate()
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceAsync(client);
        var documentId = (await CreateDocumentAsync(client, spaceId)).Id;
        await SaveBlocksAsync(spaceId, documentId, Paragraph("Alpha"));
        var (before, versionBefore) = await ReadAsync(client, spaceId, documentId);
        Clock.Advance(TimeSpan.FromMinutes(1));

        await SaveBlocksAsync(spaceId, documentId, ParagraphWithItsKeysReordered("Alpha"));
        var (after, versionAfter) = await ReadAsync(client, spaceId, documentId);

        versionAfter.ShouldBe(versionBefore);
        after.LastModifiedAt.ShouldBe(before.LastModifiedAt);
    }

    [Fact]
    public async Task OneLetterChangedInContentWrittenAnotherWay_MovesTheVersionAndTheDate()
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceAsync(client);
        var documentId = (await CreateDocumentAsync(client, spaceId)).Id;
        await SaveBlocksAsync(spaceId, documentId, Paragraph("Alpha"));
        var (_, versionBefore) = await ReadAsync(client, spaceId, documentId);
        Clock.Advance(TimeSpan.FromMinutes(1));

        await SaveBlocksAsync(spaceId, documentId, ParagraphWithItsKeysReordered("Alphb"));
        var (after, versionAfter) = await ReadAsync(client, spaceId, documentId);

        versionAfter.ShouldNotBe(versionBefore);
        after.LastModifiedAt.ShouldBe(Clock.GetUtcNow());
        SameJson(after.Blocks[0].Content.GetRawText(), Paragraph("Alphb")).ShouldBeTrue();
    }

    [Fact]
    public async Task ADocument_IsLoadedThroughItsSpaceAlone_AsOneInstance()
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceAsync(client);
        var otherSpaceId = await CreateSpaceAsync(client);
        var documentId = (await CreateDocumentAsync(client, spaceId)).Id;
        await using var scope = Fixture.Factory.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IDocumentRepository>();

        var beforeLoading = await repository.GetAsync(otherSpaceId, documentId, TestToken);
        var loaded = (await repository.GetAsync(spaceId, documentId, TestToken)).ShouldNotBeNull();

        beforeLoading.ShouldBeNull();
        (await repository.GetAsync(otherSpaceId, documentId, TestToken)).ShouldBeNull();
        (await repository.GetAsync(spaceId, documentId, TestToken)).ShouldBeSameAs(loaded);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ADocumentTheScopeRemoved_IsNotLoadedAgain(bool loadedFirst)
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceAsync(client);
        var documentId = (await CreateDocumentAsync(client, spaceId)).Id;
        await using var scope = Fixture.Factory.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IDocumentRepository>();

        if (loadedFirst)
        {
            (await repository.GetAsync(spaceId, documentId, TestToken)).ShouldNotBeNull();
        }

        (await repository.RemoveForSpacesAsync([spaceId], TestToken)).ShouldBe(1);

        (await repository.GetAsync(spaceId, documentId, TestToken)).ShouldBeNull();
        (await repository.RemoveForSpacesAsync([spaceId], TestToken)).ShouldBe(0);
    }

    [Fact]
    public async Task ReadingADocument_TakesOneQuery_ForItsVersionAndItsBlocks()
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceAsync(client);
        var documentId = (await CreateDocumentAsync(client, spaceId)).Id;
        await SaveBlocksAsync(spaceId, documentId, Paragraph("Alpha"), Paragraph("Beta"));
        var commands = new RecordedCommands();
        await using var host = commands.HostOver(Fixture.Factory);
        using var recorded = host.CreateClient();
        recorded.DefaultRequestHeaders.Authorization = client.DefaultRequestHeaders.Authorization;

        var (read, _) = await ReadAsync(recorded, spaceId, documentId);

        read.Blocks.Count.ShouldBe(2);
        var query = commands.Texts.Where(text => text.Contains("library.\"Document", StringComparison.Ordinal))
            .ShouldHaveSingleItem();
        query.ShouldContain("xmin");
        query.ShouldContain("library.\"DocumentBlocks\"");
    }

    [Fact]
    public async Task ADocumentStoredBeforeItsContentHadAFormat_IsOfTheFirstOne()
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceAsync(client);
        var documentId = (await CreateDocumentAsync(client, spaceId)).Id;

        // The default of the column is what the migration gave the rows it found.
        await Database.ExecuteAsync(
            $"""UPDATE library."Documents" SET "ContentFormat" = DEFAULT WHERE "Id" = '{documentId}'""",
            TestToken);

        (await ReadAsync(client, spaceId, documentId)).Document.ContentFormat.ShouldBe(1);
    }

    [Fact]
    public async Task ADocumentOfANewerContentFormat_IsAnsweredWithIt()
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceAsync(client);
        var documentId = (await CreateDocumentAsync(client, spaceId)).Id;

        // No route writes a format of a later version.
        await Database.ExecuteAsync(
            $"""UPDATE library."Documents" SET "ContentFormat" = 2 WHERE "Id" = '{documentId}'""",
            TestToken);

        (await ReadAsync(client, spaceId, documentId)).Document.ContentFormat.ShouldBe(2);
    }

    [Fact]
    public async Task TwoBlocksAtTheSamePlaceOfADocument_AreRefusedByTheDatabase()
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceAsync(client);
        var documentId = (await CreateDocumentAsync(client, spaceId)).Id;
        Task WriteAtTheFirstPlace(string type) => Database.ExecuteAsync(
            $"""
             INSERT INTO library."DocumentBlocks" ("DocumentId", "Order", "Type", "Content")
             VALUES ('{documentId}', 0, '{type}', '[]')
             """,
            TestToken);
        await WriteAtTheFirstPlace("TEXT");

        var refused = await Should.ThrowAsync<DbException>(() => WriteAtTheFirstPlace("OTHER"));

        refused.SqlState.ShouldBe("23505");
    }

    private static string Paragraph(string text) =>
        $$"""[{"type":"paragraph","content":[{"type":"text","text":"{{text}}","marks":[{"type":"bold"},{"type":"italic"}]}]}]""";

    private static string ParagraphWithItsKeysReordered(string text) =>
        $$"""[{"content":[{"marks":[{"type":"bold"},{"type":"italic"}],"text":"{{text}}","type":"text"}],"type":"paragraph"}]""";

    private static string NestedList(int levels)
    {
        string paragraph = Paragraph("Alpha")[1..^1];
        string list = string.Empty;

        for (int level = 0; level < levels; level++)
        {
            string children = list.Length == 0 ? paragraph : $"{paragraph},{list}";
            list = $$"""{"type":"bulletList","content":[{"type":"listItem","content":[{{children}}]}]}""";
        }

        return $"[{list}]";
    }

    private static bool SameJson(string actual, string expected)
    {
        using var left = JsonDocument.Parse(actual);
        using var right = JsonDocument.Parse(expected);

        return JsonElement.DeepEquals(left.RootElement, right.RootElement);
    }

    private async Task SaveBlocksAsync(Guid spaceId, Guid documentId, params string[] contents)
    {
        await using var scope = Fixture.Factory.Services.CreateAsyncScope();
        var document = await scope.ServiceProvider.GetRequiredService<IDocumentRepository>()
            .GetAsync(spaceId, documentId, TestToken);

        document.ShouldNotBeNull().ReplaceBlocks(
            [.. contents.Select(content => new DocumentBlock(BlockType.Text, new BlockContent(content)))]);
        await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(TestToken);
    }

    private async Task<IReadOnlyList<DocumentBlock>> LoadBlocksAsync(Guid spaceId, Guid documentId)
    {
        await using var scope = Fixture.Factory.Services.CreateAsyncScope();
        Document? document = await scope.ServiceProvider.GetRequiredService<IDocumentRepository>()
            .GetAsync(spaceId, documentId, TestToken);

        return document.ShouldNotBeNull().Blocks;
    }

    private static async Task<(DocumentResponse Document, string Version)> ReadAsync(
        HttpClient client,
        Guid spaceId,
        Guid documentId)
    {
        using var response = await client.GetAsync(
            new Uri($"{_spacesRoute}/{spaceId}/documents/{documentId}", UriKind.Relative),
            TestToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        return (await ApiJson.ReadAsync<DocumentResponse>(response, TestToken), response.Headers.ETag!.Tag);
    }

    private static async Task<Guid> CreateSpaceAsync(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync(
            _spacesRoute,
            new CreateSpaceRequest("Alpha", null, null, "CAMPAIGN"),
            TestToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        return (await ApiJson.ReadAsync<SpaceResponse>(response, TestToken)).Id;
    }

    private static async Task<DocumentResponse> CreateDocumentAsync(HttpClient client, Guid spaceId)
    {
        using var response = await client.PostAsJsonAsync(
            new Uri($"{_spacesRoute}/{spaceId}/documents", UriKind.Relative),
            new CreateDocumentRequest("Alpha", null),
            TestToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        return await ApiJson.ReadAsync<DocumentResponse>(response, TestToken);
    }
}
