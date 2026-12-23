using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Haversack.Api.Features.Library.Contracts.Requests;
using Haversack.Api.Features.Library.Contracts.Responses;
using Haversack.Api.Features.Spaces.Contracts.Requests;
using Haversack.Api.Features.Spaces.Contracts.Responses;
using Haversack.Api.IntegrationTests.Infrastructure;
using Haversack.Domain.Features.Library.Model.Entities;
using Haversack.Domain.Features.Library.Repositories;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;
using Xunit;

namespace Haversack.Api.IntegrationTests.Features.Library;

public sealed class DocumentContentSaveTests(ApiFixture fixture) : IntegrationTestBase(fixture)
{
    private const string _spacesRoute = "/api/v1/spaces";

    private const int _mebibyte = 1024 * 1024;

    private const string _everyNodeAndMark = """
        [
          {"type":"heading","attrs":{"level":1},"content":[{"type":"text","text":"Été à Brême 🎲"}]},
          {"type":"heading","attrs":{"level":2},"content":[{"type":"text","text":"  Deux espaces  "}]},
          {"type":"paragraph"},
          {"type":"paragraph","content":[
            {"type":"text","text":"nu "},
            {"type":"text","text":"<script>alert(1)</script>","marks":[{"type":"bold"}]},
            {"type":"text","text":"penché","marks":[{"type":"italic"}]},
            {"type":"text","text":"les deux","marks":[{"type":"italic"},{"type":"bold"}]}]},
          {"type":"bulletList","content":[{"type":"listItem","content":[
            {"type":"paragraph","content":[{"type":"text","text":"puce"}]},
            {"type":"orderedList","attrs":{"start":3},"content":[{"type":"listItem","content":[{"type":"paragraph"}]}]}]}]}
        ]
        """;

    [Fact]
    public async Task TheContentSaved_IsReadBackNodeForNodeAndInOrder_ThenEmptied()
    {
        var document = await ADocumentAsync();
        string[] contents = [_everyNodeAndMark, Paragraph("Beta"), Paragraph("Alpha")];

        using var saved = await SaveAsync(document, BodyOf(contents), await VersionOfAsync(document));

        saved.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await saved.Content.ReadAsByteArrayAsync(TestToken)).ShouldBeEmpty();
        var (read, _) = await ReadAsync(document);
        read.Blocks.Count.ShouldBe(contents.Length);
        read.Blocks.Select(block => block.Type).ShouldAllBe(type => type == "TEXT");
        read.Blocks.Zip(contents).ShouldAllBe(pair => SameJson(pair.First.Content.GetRawText(), pair.Second));

        using var emptied = await SaveAsync(document, BodyOf(), await VersionOfAsync(document));

        emptied.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await ReadAsync(document)).Document.Blocks.ShouldBeEmpty();
    }

    [Fact]
    public async Task TwoBlocksSavedInTheOtherOrder_AreReadInThatOrder()
    {
        var document = await ADocumentAsync();
        using var first = await SaveAsync(
            document,
            BodyOf(Paragraph("Alpha"), Paragraph("Beta")),
            await VersionOfAsync(document));

        using var second = await SaveAsync(
            document,
            BodyOf(Paragraph("Beta"), Paragraph("Alpha")),
            first.Headers.ETag!.ToString());

        second.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var (read, _) = await ReadAsync(document);
        read.Blocks.Zip([Paragraph("Beta"), Paragraph("Alpha")])
            .ShouldAllBe(pair => SameJson(pair.First.Content.GetRawText(), pair.Second));
    }

    [Fact]
    public async Task TheETagOfASave_IsTheOneOfTheNextRead_AndAllowsASecondSave()
    {
        var document = await ADocumentAsync();
        string created = await VersionOfAsync(document);

        using var first = await SaveAsync(document, BodyOf(Paragraph("Alpha")), created);
        string answered = first.Headers.ETag!.ToString();

        answered.ShouldNotBe(created);
        (await VersionOfAsync(document)).ShouldBe(answered);

        using var second = await SaveAsync(document, BodyOf(Paragraph("Beta")), answered);

        second.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        second.Headers.ETag!.ToString().ShouldNotBe(answered);
    }

    [Fact]
    public async Task ASave_ChangesTheDateOfTheDocument_AndNeitherTheDateNorTheOrderOfTheSpaces()
    {
        var document = await ADocumentAsync();
        Clock.Advance(TimeSpan.FromMinutes(1));
        await CreateSpaceAsync(document.Client);
        string listedBefore = await ListedSpacesAsync(document.Client);
        var datesBefore = await SpaceDatesAsync();
        Clock.Advance(TimeSpan.FromMinutes(1));

        using var saved = await SaveAsync(document, BodyOf(Paragraph("Alpha")), await VersionOfAsync(document));

        saved.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await ReadAsync(document)).Document.LastModifiedAt.ShouldBe(Clock.GetUtcNow());
        (await ListedSpacesAsync(document.Client)).ShouldBe(listedBefore);
        (await SpaceDatesAsync()).ShouldBe(datesBefore);
    }

    [Fact]
    public async Task FiveLevelsOfListWithBoldAndItalic_AreSaved_AndASixthIsRefused()
    {
        var document = await ADocumentAsync();

        using var five = await SaveAsync(document, BodyOf(NestedList(5)), await VersionOfAsync(document));

        five.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var block = (await ReadAsync(document)).Document.Blocks.ShouldHaveSingleItem();
        SameJson(block.Content.GetRawText(), NestedList(5)).ShouldBeTrue();

        await ShouldBeRefusedAsync(document, BodyOf(NestedList(6)));
    }

    [Fact]
    public async Task AThousandBlocks_AreSaved_AndOneMoreIsRefused()
    {
        var document = await ADocumentAsync();
        string[] thousand = [.. Enumerable.Repeat(Paragraph("Alpha"), 1000)];

        using var saved = await SaveAsync(document, BodyOf(thousand), await VersionOfAsync(document));

        saved.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await ReadAsync(document)).Document.Blocks.Count.ShouldBe(1000);

        await ShouldBeRefusedAsync(document, BodyOf([.. thousand, Paragraph("Alpha")]));
    }

    public static TheoryData<string> RefusedBodies
    {
        get
        {
            string paragraph = Paragraph("Alpha");

            return new()
            {
                """{"contentFormat":2,"blocks":[]}""",
                """{"blocks":[]}""",
                """{"contentFormat":1}""",
                """{"contentFormat":1,"blocks":null}""",
                """{"contentFormat":1,"blocks":[null]}""",
                """{"contentFormat":1,"blocks":[{"type":"TEXT"}]}""",
                """{"contentFormat":1,"blocks":[{"type":"TEXT","content":null}]}""",
                $$"""{"contentFormat":1,"blocks":[{"content":{{paragraph}}}]}""",
                $$"""{"contentFormat":1,"blocks":[{"type":"IMAGE","content":{{paragraph}}}]}""",
                $$"""{"contentFormat":1,"blocks":[{"type":"\u0000","content":{{paragraph}}}]}""",
                $$"""{"contentFormat":1,"blocks":[{"type":"\ud800","content":{{paragraph}}}]}""",
                """{"contentFormat":1,"blocks":[],"title":"Beta"}""",
                """{"contentFormat":1,"blocks":[],"\ud800":1}""",
                $$"""{"contentFormat":1,"blocks":[{"type":"TEXT","content":{{paragraph}},"visibility":"PLAYERS"}]}""",
                BodyOf("[]"),
                BodyOf("""[{"type":"image","attrs":{"src":"x"}}]"""),
                BodyOf("""[{"type":"script"}]"""),
                BodyOf("""[{"type":"paragraph","attrs":{"visibility":"PLAYERS"}}]"""),
                BodyOf("""[{"type":"paragraph","type":"paragraph"}]"""),
                BodyOf("""[{"type":"paragraph","content":[{"type":"text","text":"a\u0000b"}]}]"""),
                BodyOf("""[{"type":"paragraph","content":[{"type":"text","text":"\ud800"}]}]"""),
                BodyOf("""[{"type":"paragraph","\udc00":1}]"""),
                BodyOf("""[{"type":"paragraph\u0000"}]"""),
            };
        }
    }

    [Theory]
    [MemberData(nameof(RefusedBodies))]
    public async Task ARefusedBody_Answers400_AndLeavesTheDocumentAsItWas(string body) =>
        await ShouldBeRefusedAsync(await ADocumentHoldingSomethingAsync(), body);

    [Theory]
    [InlineData("""{"contentFormat":1,"blocks":[{"type":"TEXT","content":[{"type":"paragraph","content":[{"type":"text","text":"~"}]}]}]}""")]
    [InlineData("""{"contentFormat":1,"blocks":[{"type":"TEXT","content":[{"type":"paragraph","~":1}]}]}""")]
    [InlineData("""{"contentFormat":1,"blocks":[{"type":"~","content":[]}]}""")]
    [InlineData("""{"contentFormat":1,"blocks":[],"~":1}""")]
    public async Task ABodyThatIsNotUtf8_Answers400_AndLeavesTheDocumentAsItWas(string bodyWithAPlaceholder)
    {
        byte[] body = Encoding.UTF8.GetBytes(bodyWithAPlaceholder);
        body[Array.IndexOf(body, (byte)'~')] = 0xFF;

        await ShouldBeRefusedAsync(await ADocumentHoldingSomethingAsync(), body);
    }

    // 200,000 nulls hold in the body this route admits.
    [Theory]
    [InlineData(1_000, 128 * 1024)]
    [InlineData(200_000, 1024)]
    public async Task ABodyOfRefusedBlocks_GetsAShortAnswer(int blocks, int bytesAtMost)
    {
        var document = await ADocumentAsync();
        string nulls = string.Join(',', Enumerable.Repeat("null", blocks));

        using var response = await SaveAsync(
            document,
            $$"""{"contentFormat":1,"blocks":[{{nulls}}]}""",
            await VersionOfAsync(document));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsByteArrayAsync(TestToken)).Length.ShouldBeLessThan(bytesAtMost);
    }

    [Fact]
    public async Task AMebibyteOfContentInAccentedBlocks_IsSaved_AndOneByteMoreIsTooLarge()
    {
        var document = await ADocumentAsync();
        string half = ContentOfBytes(_mebibyte / 2);

        using var saved = await SaveAsync(document, BodyOf(half, half), await VersionOfAsync(document));

        saved.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await ReadAsync(document)).Document.Blocks.Count.ShouldBe(2);

        await ShouldBeTooLargeAsync(document, BodyOf(half, ContentOfBytes((_mebibyte / 2) + 1)), "document.tooLarge");
    }

    [Fact]
    public async Task ABodyOverItsOwnLimit_IsTooLargeAsARequest()
    {
        var document = await ADocumentHoldingSomethingAsync();

        await ShouldBeTooLargeAsync(document, BodyOf(ContentOfBytes(_mebibyte + (64 * 1024))), "request.tooLarge");
    }

    [Fact]
    public async Task AVersionChangedSinceItWasRead_Answers412_AndLeavesTheDocumentAsItWas()
    {
        var document = await ADocumentAsync();
        string read = await VersionOfAsync(document);
        using var first = await SaveAsync(document, BodyOf(Paragraph("Alpha")), read);
        first.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        await ShouldChangeNothingAsync(
            document,
            () => SaveAsync(document, BodyOf(Paragraph("Beta")), read),
            HttpStatusCode.PreconditionFailed,
            "precondition.failed");
    }

    [Fact]
    public async Task TwoSavesAtOnce_FromOneVersion_GiveOne204AndOne409_AndKeepTheBlocksOfTheWinnerAlone()
    {
        var document = await ADocumentAsync();
        // Both write over these two: the key of a block refuses neither, only the version of the document does.
        using var seeded = await SaveAsync(
            document,
            BodyOf(Paragraph("Kept"), Paragraph("Kept")),
            await VersionOfAsync(document));
        string version = seeded.Headers.ETag!.ToString();
        var bothHaveRead = new Rendezvous(2);
        await using var host = Fixture.Factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(
            services => HoldEveryReadUntil(services, bothHaveRead)));
        using var held = host.CreateClient();
        held.DefaultRequestHeaders.Authorization = document.Client.DefaultRequestHeaders.Authorization;
        string[][] sent =
        [
            [Paragraph("Alpha"), Paragraph("Beta")],
            [Paragraph("Gamma"), Paragraph("Delta"), Paragraph("Epsilon")],
        ];

        var responses = await Task.WhenAll(
            sent.Select(contents => SaveAsync(document with { Client = held }, BodyOf(contents), version)));

        responses.Select(response => response.StatusCode)
            .ShouldBe([HttpStatusCode.NoContent, HttpStatusCode.Conflict], ignoreOrder: true);
        int winner = Array.FindIndex(responses, response => response.StatusCode == HttpStatusCode.NoContent);
        (await ApiJson.ReadProblemAsync(responses[1 - winner], TestToken)).Code.ShouldBe("concurrency.conflict");
        var (read, _) = await ReadAsync(document);
        read.Blocks.Count.ShouldBe(sent[winner].Length);
        read.Blocks.Zip(sent[winner]).ShouldAllBe(pair => SameJson(pair.First.Content.GetRawText(), pair.Second));

        foreach (var response in responses)
        {
            response.Dispose();
        }
    }

    [Fact]
    public async Task ASaveNamingNoVersion_Answers428_AndLeavesTheDocumentAsItWas()
    {
        var document = await ADocumentHoldingSomethingAsync();

        await ShouldChangeNothingAsync(
            document,
            () => SaveAsync(document, BodyOf(Paragraph("Beta")), ifMatch: null),
            HttpStatusCode.PreconditionRequired,
            "precondition.required");
    }

    [Fact]
    public async Task ADocumentOfAnotherSpace_Answers404_AndKeepsItsContent()
    {
        var document = await ADocumentHoldingSomethingAsync();
        var crossed = document with { SpaceId = await CreateSpaceAsync(document.Client) };
        string version = await VersionOfAsync(document);

        await ShouldChangeNothingAsync(
            document,
            () => SaveAsync(crossed, BodyOf(Paragraph("Beta")), version),
            HttpStatusCode.NotFound,
            "document.notFound");
    }

    [Fact]
    public async Task ADocumentOfAnotherAccountsSpace_Answers404_AndKeepsItsContent()
    {
        var document = await ADocumentHoldingSomethingAsync();
        var (intruder, _, _) = await SignInAsync("intruder");
        string version = await VersionOfAsync(document);

        await ShouldChangeNothingAsync(
            document,
            () => SaveAsync(document with { Client = intruder }, BodyOf(Paragraph("Beta")), version),
            HttpStatusCode.NotFound,
            "space.notFound");
    }

    [Fact]
    public async Task AnyVersionOfAnAbsentDocument_Answers412()
    {
        var document = await ADocumentAsync();

        using var response = await SaveAsync(document with { Id = Guid.CreateVersion7() }, BodyOf(), "*");

        response.StatusCode.ShouldBe(HttpStatusCode.PreconditionFailed);
    }

    private sealed record Target(HttpClient Client, Guid SpaceId, Guid Id)
    {
        public Uri Uri => new($"{_spacesRoute}/{SpaceId}/documents/{Id}", UriKind.Relative);

        public Uri ContentUri => new($"{_spacesRoute}/{SpaceId}/documents/{Id}/content", UriKind.Relative);
    }

    private static string Paragraph(string text) =>
        $$"""[{"type":"paragraph","content":[{"type":"text","text":"{{text}}"}]}]""";

    private static string ContentOfBytes(int bytes)
    {
        int text = bytes - Encoding.UTF8.GetByteCount(Paragraph(string.Empty));

        return Paragraph(new string('é', text / 2) + new string('a', text % 2));
    }

    private static string NestedList(int levels)
    {
        const string paragraph =
            """{"type":"paragraph","content":[{"type":"text","text":"Alpha","marks":[{"type":"bold"},{"type":"italic"}]}]}""";
        string list = string.Empty;

        for (int level = 0; level < levels; level++)
        {
            string children = list.Length == 0 ? paragraph : $"{paragraph},{list}";
            list = $$"""{"type":"bulletList","content":[{"type":"listItem","content":[{{children}}]}]}""";
        }

        return $"[{list}]";
    }

    private static string BodyOf(params string[] contents)
    {
        var blocks = contents.Select(content => $$"""{"type":"TEXT","content":{{content}}}""");

        return $$"""{"contentFormat":1,"blocks":[{{string.Join(',', blocks)}}]}""";
    }

    private static bool SameJson(string actual, string expected)
    {
        using var left = JsonDocument.Parse(actual);
        using var right = JsonDocument.Parse(expected);

        return JsonElement.DeepEquals(left.RootElement, right.RootElement);
    }

    private static Task<HttpResponseMessage> SaveAsync(Target document, string body, string? ifMatch) =>
        SaveAsync(document, Encoding.UTF8.GetBytes(body), ifMatch);

    private static async Task<HttpResponseMessage> SaveAsync(Target document, byte[] body, string? ifMatch)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, document.ContentUri)
        {
            Content = new ByteArrayContent(body),
        };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");

        if (ifMatch is not null)
        {
            request.Headers.Add("If-Match", ifMatch);
        }

        return await document.Client.SendAsync(request, TestToken);
    }

    private static void HoldEveryReadUntil(IServiceCollection services, Rendezvous rendezvous)
    {
        var repository = services.Single(descriptor => descriptor.ServiceType == typeof(IDocumentRepository))
            .ImplementationType!;

        services.Replace(ServiceDescriptor.Scoped<IDocumentRepository>(provider => new HeldDocumentRepository(
            (IDocumentRepository)ActivatorUtilities.CreateInstance(provider, repository),
            rendezvous)));
    }

    private Task ShouldBeRefusedAsync(Target document, string body) =>
        ShouldBeRefusedAsync(document, Encoding.UTF8.GetBytes(body));

    private async Task ShouldBeRefusedAsync(Target document, byte[] body)
    {
        string version = await VersionOfAsync(document);

        await ShouldChangeNothingAsync(
            document,
            () => SaveAsync(document, body, version),
            HttpStatusCode.BadRequest,
            "request.validationFailed");
    }

    private async Task ShouldBeTooLargeAsync(Target document, string body, string code)
    {
        string version = await VersionOfAsync(document);

        await ShouldChangeNothingAsync(
            document,
            () => SaveAsync(document, body, version),
            HttpStatusCode.RequestEntityTooLarge,
            code);
    }

    private async Task ShouldChangeNothingAsync(
        Target document,
        Func<Task<HttpResponseMessage>> save,
        HttpStatusCode status,
        string code)
    {
        var (before, versionBefore) = await ReadAsync(document);
        Clock.Advance(TimeSpan.FromMinutes(1));

        using var response = await save();

        response.StatusCode.ShouldBe(status);
        (await ApiJson.ReadProblemAsync(response, TestToken)).Code.ShouldBe(code);
        var (after, versionAfter) = await ReadAsync(document);
        versionAfter.ShouldBe(versionBefore);
        after.LastModifiedAt.ShouldBe(before.LastModifiedAt);
        after.Blocks.Select(block => block.Content.GetRawText())
            .ShouldBe(before.Blocks.Select(block => block.Content.GetRawText()));
    }

    private async Task<Target> ADocumentAsync()
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceAsync(client);

        using var response = await client.PostAsJsonAsync(
            new Uri($"{_spacesRoute}/{spaceId}/documents", UriKind.Relative),
            new CreateDocumentRequest("Alpha", null),
            TestToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        return new Target(client, spaceId, (await ApiJson.ReadAsync<DocumentResponse>(response, TestToken)).Id);
    }

    private async Task<Target> ADocumentHoldingSomethingAsync()
    {
        var document = await ADocumentAsync();

        using var saved = await SaveAsync(document, BodyOf(Paragraph("Kept")), await VersionOfAsync(document));

        saved.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        return document;
    }

    private static async Task<(DocumentResponse Document, string Version)> ReadAsync(Target document)
    {
        using var response = await document.Client.GetAsync(document.Uri, TestToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        return (await ApiJson.ReadAsync<DocumentResponse>(response, TestToken), response.Headers.ETag!.ToString());
    }

    private static async Task<string> VersionOfAsync(Target document) => (await ReadAsync(document)).Version;

    private static async Task<Guid> CreateSpaceAsync(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync(
            _spacesRoute,
            new CreateSpaceRequest("Alpha", null, null, "CAMPAIGN"),
            TestToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        return (await ApiJson.ReadAsync<SpaceResponse>(response, TestToken)).Id;
    }

    private static Task<string> ListedSpacesAsync(HttpClient client) =>
        client.GetStringAsync(new Uri(_spacesRoute, UriKind.Relative), TestToken);

    private Task<IReadOnlyList<string>> SpaceDatesAsync() =>
        Database.QueryAsync("""SELECT "LastChangedAt"::text FROM spaces."Spaces" ORDER BY "Id" """, TestToken);

    private sealed class HeldDocumentRepository(IDocumentRepository documents, Rendezvous rendezvous)
        : IDocumentRepository
    {
        public async Task<Document?> GetAsync(
            Guid spaceId,
            Guid documentId,
            CancellationToken cancellationToken = default)
        {
            var document = await documents.GetAsync(spaceId, documentId, cancellationToken);
            await rendezvous.ArriveAsync(cancellationToken);

            return document;
        }

        public Task<int> RemoveForSpacesAsync(
            IReadOnlyList<Guid> spaceIds,
            CancellationToken cancellationToken = default) =>
            documents.RemoveForSpacesAsync(spaceIds, cancellationToken);

        public void Add(Document aggregate) => documents.Add(aggregate);
    }
}
