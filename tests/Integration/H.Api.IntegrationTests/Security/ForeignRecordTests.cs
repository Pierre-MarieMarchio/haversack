using System.Net;
using System.Net.Http.Headers;
using System.Reflection;
using Haversack.Api.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace Haversack.Api.IntegrationTests.Security;

public sealed class ForeignRecordTests(ApiFixture fixture) : IntegrationTestBase(fixture)
{
    // Precise, so that a versioned write reaches the owner's lookup: without it the answer is 428, and under "*" 412.
    private static readonly EntityTagHeaderValue _aPreciseVersion = new("\"AAAAAQ\"");

    private static readonly Dictionary<string, string> _writesNamingNoVersion = new(StringComparer.Ordinal)
    {
        ["DELETE api/v{version:apiVersion}/auth/sessions/{sessionId:guid}"] = "A session is read through the list alone.",
        ["POST api/v{version:apiVersion}/auth/passkeys/{credentialId}/remove"] = "A passkey is read through the list alone.",
        ["POST api/v{version:apiVersion}/spaces/{spaceId:guid}/documents"] = "A document is created under its space, whose version it does not change.",
        ["POST api/v{version:apiVersion}/spaces/{spaceId:guid}/search"] = "A search writes nothing: it is a POST so that no address carries the searched text.",
    };

    [Fact]
    public void EveryRouteThatNamesARecord_DeclaresHowToGiveOneToAnotherAccount()
    {
        var named = RoutesNamingARecord();

        named.ShouldNotBeEmpty("The endpoint data source read as empty, so nothing below is checked.");

        string[] declared = [.. Declared().Select(record => record.Route), .. Declarations<string>(nameof(OpenAcrossAccountsOf))];

        string[] undeclared = [.. named.Except(declared)];
        string[] stale = [.. declared.Except(named)];

        undeclared.ShouldBeEmpty(
            "These routes name a record, so another account can aim them at one that is not theirs. Declare each " +
            "one in its feature's test class, through IDeclaresForeignRecords: how to give an owner such a record, " +
            "or, for a route whose purpose is to reach any account's record, that it is open across accounts.");

        stale.ShouldBeEmpty("These declarations name a route the API no longer has.");

        declared.CountBy(route => route).ShouldAllBe(route => route.Value == 1, "a route is declared once.");
    }

    [Fact]
    public async Task AnotherAccountsRecord_IsAnsweredOnEveryRouteExactlyAsAnAbsentOne()
    {
        var declared = Declared();
        declared.ShouldNotBeEmpty("No test class declares a record, so nothing below is checked.");

        var offenders = new List<string>();

        foreach (var record in declared)
        {
            var scene = await SetTheSceneAsync();

            string id = await record.SeedAsync(scene);
            string absent = record.AbsentId();

            var (foreignStatus, foreignBody) = await CallAsync(record, scene, id);
            var (absentStatus, absentBody) = await CallAsync(record, scene, absent);

            if (foreignStatus != HttpStatusCode.NotFound || absentStatus != HttpStatusCode.NotFound)
            {
                offenders.Add($"{record.Route}: {(int)foreignStatus} for another account's record, {(int)absentStatus} for an absent one");
            }
            else if (WithoutIds(foreignBody, id) != WithoutIds(absentBody, absent))
            {
                offenders.Add($"{record.Route}: the bodies differ, {foreignBody} against {absentBody}");
            }
            else if (!await record.IsStillThereAsync(scene, id))
            {
                offenders.Add($"{record.Route}: answered 404, yet acted on the record");
            }
        }

        offenders.ShouldBeEmpty(
            "Ownership is in the query (ADR 0004): another account's record is answered exactly as one that does " +
            "not exist, the same status and the same body but for the id, and is left untouched. Any difference " +
            "tells a caller which ids are real.");
    }

    [Fact]
    public async Task EveryWriteToAVersionedRecord_IsRefusedWithoutIfMatch()
    {
        var broken = new Dictionary<string, string>(StringComparer.Ordinal);
        int versioned = 0;

        foreach (var record in Declared().Where(record => record.Route.Split(' ')[0] is "POST" or "PUT" or "PATCH" or "DELETE"))
        {
            var scene = await SetTheSceneAsync();
            string id = await record.SeedAsync(scene);

            using var write = RequestFor(record, scene, id);
            string path = write.RequestUri!.OriginalString;
            string last = SegmentsOf(id)[^1];
            var written = new Uri(path[..(path.LastIndexOf(last, StringComparison.Ordinal) + last.Length)], UriKind.Relative);

            using var read = await scene.Owner.Client.GetAsync(written, TestToken);

            if (read.StatusCode != HttpStatusCode.OK)
            {
                broken.Add(record.Route, $"the GET of its record answers {(int)read.StatusCode}");
                continue;
            }

            if (read.Headers.ETag is null)
            {
                continue;
            }

            versioned++;

            using var response = await scene.Owner.Client.SendAsync(write, TestToken);

            if (response.StatusCode != HttpStatusCode.PreconditionRequired
                || (await ApiJson.ReadProblemAsync(response, TestToken)).Code != "precondition.required")
            {
                broken.Add(record.Route, $"{(int)response.StatusCode} without If-Match");
            }
            else if (!await record.IsStillThereAsync(scene, id))
            {
                broken.Add(record.Route, "answered 428, yet acted on the record");
            }
        }

        versioned.ShouldBePositive("No declared write reads as versioned, so nothing below is checked.");

        string[] offenders = [.. broken
            .Where(entry => !_writesNamingNoVersion.ContainsKey(entry.Key))
            .Select(entry => $"{entry.Key}: {entry.Value}")];
        string[] stale = [.. _writesNamingNoVersion.Keys.Except(broken.Keys)];

        offenders.ShouldBeEmpty(
            "A write to a record that publishes an ETag names the version it read: its action goes through " +
            "ReadPrecondition, or a caller overwrites what they never saw. A GET that does not answer 200 cannot " +
            "say whether the record has a version: give the record that read. A write with no version to name, " +
            "such as a POST creating under a versioned parent, goes in _writesNamingNoVersion in this file, " +
            "with the reason.");

        stale.ShouldBeEmpty(
            "These entries excuse nothing: the write is no longer declared, or it keeps the rule without its " +
            "entry. Delete each one from _writesNamingNoVersion in this file.");
    }

    private async Task<ForeignRecordScene> SetTheSceneAsync() =>
        new(Fixture, await SignInAsync("owner"), await SignInAsync("intruder"), TestToken);

    private string[] RoutesNamingARecord() =>
        [.. Fixture.Factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.Metadata.GetMetadata<IAllowAnonymous>() is null)
            .Where(endpoint => endpoint.RoutePattern.Parameters.Any(parameter => parameter.Name != "version"))
            .SelectMany(endpoint => (endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? [])
                .Select(method => $"{method} {endpoint.RoutePattern.RawText}"))
            .Distinct()
            .Order(StringComparer.Ordinal)];

    private static List<ForeignRecord> Declared() => Declarations<ForeignRecord>(nameof(ForeignRecordsOf));

    private static List<T> Declarations<T>(string reader)
    {
        var read = typeof(ForeignRecordTests).GetMethod(reader, BindingFlags.NonPublic | BindingFlags.Static)!;

        return [.. typeof(ForeignRecordTests).Assembly.GetTypes()
            .Where(type => type.IsClass && type.IsAssignableTo(typeof(IDeclaresForeignRecords)))
            .SelectMany(type => (IEnumerable<T>)read.MakeGenericMethod(type).Invoke(null, null)!)];
    }

    private static IEnumerable<ForeignRecord> ForeignRecordsOf<TFeature>()
        where TFeature : IDeclaresForeignRecords => TFeature.ForeignRecords;

    private static IEnumerable<string> OpenAcrossAccountsOf<TFeature>()
        where TFeature : IDeclaresForeignRecords => TFeature.RoutesOpenAcrossAccounts;

    private static async Task<(HttpStatusCode Status, string Body)> CallAsync(ForeignRecord record, ForeignRecordScene scene, string id)
    {
        using var request = RequestFor(record, scene, id);

        if (request.Method != HttpMethod.Get && request.Method != HttpMethod.Head)
        {
            request.Headers.IfMatch.Add(_aPreciseVersion);
        }

        using var response = await scene.Intruder.Client.SendAsync(request, scene.CancellationToken);

        return (response.StatusCode, ApiJson.WithoutTraceId(await response.Content.ReadAsStringAsync(scene.CancellationToken)));
    }

    private static string[] SegmentsOf(string id) => id.Split('/');

    private static string WithoutIds(string body, string id) =>
        SegmentsOf(id).Aggregate(body, (text, segment) => text.Replace(segment, "·", StringComparison.Ordinal));

    private static HttpRequestMessage RequestFor(ForeignRecord record, ForeignRecordScene scene, string id)
    {
        string[] route = record.Route.Split(' ', 2);
        var template = RoutePatternFactory.Parse(route[1]);
        var segments = new Queue<string>(SegmentsOf(id));
        segments.Count.ShouldBe(
            template.Parameters.Count(parameter => parameter.Name != "version"),
            $"{record.Route} is filled from '{id}': write one segment for each of its parameters, in the route's order, "
            + "as <space>/<document>.");
        string path = "/" + string.Join('/', template.PathSegments.Select(segment => string.Concat(segment.Parts.Select(part => part switch
        {
            RoutePatternParameterPart { Name: "version" } => "1",
            RoutePatternParameterPart => segments.Dequeue(),
            RoutePatternLiteralPart literal => literal.Content,
            _ => throw new InvalidOperationException($"{record.Route} has a part this test cannot fill."),
        }))));

        return new HttpRequestMessage(new HttpMethod(route[0]), new Uri(path, UriKind.Relative))
        {
            Content = record.Body(scene),
        };
    }
}
