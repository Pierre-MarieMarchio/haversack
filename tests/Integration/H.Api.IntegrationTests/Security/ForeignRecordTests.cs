using System.Buffers.Text;
using System.Net;
using System.Security.Cryptography;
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
    private const string _accounts = "api/v{version:apiVersion}/auth/accounts/{userId:guid}";

    private static readonly string[] _administration =
    [
        $"DELETE {_accounts}",
        $"DELETE {_accounts}/lockout",
        $"DELETE {_accounts}/roles/{{role}}",
        $"DELETE {_accounts}/two-factor",
        $"GET {_accounts}/security-events",
        $"POST {_accounts}/lockout",
        $"PUT {_accounts}/roles/{{role}}",
    ];

    [Fact]
    public void EveryRouteThatNamesARecord_DeclaresHowToGiveOneToAnotherAccount()
    {
        var named = RoutesNamingARecord();

        named.ShouldNotBeEmpty("The endpoint data source read as empty, so nothing below is checked.");
        named.ShouldContain(_administration[0]);

        string[] undeclared = [.. named.Except(_administration).Except(Declared().Select(record => record.Route))];
        string[] stale = [.. Declared().Select(record => record.Route).Except(named.Except(_administration))];

        undeclared.ShouldBeEmpty(
            "These routes name a record, so another account can aim them at one that is not theirs. Declare each " +
            "one in its feature's test class, through IDeclaresForeignRecords, or, for a route whose very purpose " +
            "is to reach another account, add it to the administration list above.");

        stale.ShouldBeEmpty("These declarations name a route the API no longer has.");

        Declared().CountBy(record => record.Route).ShouldAllBe(
            route => route.Value == 1,
            "a route is declared once.");
    }

    [Fact]
    public async Task AnotherAccountsRecord_IsAnsweredOnEveryRouteExactlyAsAnAbsentOne()
    {
        var declared = Declared();
        declared.ShouldNotBeEmpty("No test class declares a record, so nothing below is checked.");

        var offenders = new List<string>();

        foreach (var record in declared)
        {
            var scene = new ForeignRecordScene(Fixture, await SignInAsync("owner"), await SignInAsync("intruder"), TestToken);

            string id = await record.SeedAsync(scene);
            string absent = AbsentLike(id);

            var (foreignStatus, foreignBody) = await CallAsync(record, scene, id);
            var (absentStatus, absentBody) = await CallAsync(record, scene, absent);

            if (foreignStatus != HttpStatusCode.NotFound || absentStatus != HttpStatusCode.NotFound)
            {
                offenders.Add($"{record.Route}: {(int)foreignStatus} for another account's record, {(int)absentStatus} for an absent one");
            }
            else if (foreignBody.Replace(id, "·", StringComparison.Ordinal) != absentBody.Replace(absent, "·", StringComparison.Ordinal))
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

    private string[] RoutesNamingARecord() =>
        [.. Fixture.Factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.Metadata.GetMetadata<IAllowAnonymous>() is null)
            .Where(endpoint => endpoint.RoutePattern.Parameters.Any(parameter => parameter.Name != "version"))
            .SelectMany(endpoint => (endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? [])
                .Select(method => $"{method} {endpoint.RoutePattern.RawText}"))
            .Distinct()
            .Order(StringComparer.Ordinal)];

    private static List<ForeignRecord> Declared() =>
        [.. typeof(ForeignRecordTests).Assembly.GetTypes()
            .Where(type => type.IsClass && type.IsAssignableTo(typeof(IDeclaresForeignRecords)))
            .SelectMany(type => (IEnumerable<ForeignRecord>)type
                .GetProperty(nameof(IDeclaresForeignRecords.ForeignRecords))!
                .GetValue(null)!)];

    private static async Task<(HttpStatusCode Status, string Body)> CallAsync(ForeignRecord record, ForeignRecordScene scene, string id)
    {
        string[] route = record.Route.Split(' ', 2);
        var template = RoutePatternFactory.Parse(route[1]);
        string path = "/" + string.Join('/', template.PathSegments.Select(segment => string.Concat(segment.Parts.Select(part => part switch
        {
            RoutePatternParameterPart { Name: "version" } => "1",
            RoutePatternParameterPart => id,
            RoutePatternLiteralPart literal => literal.Content,
            _ => throw new InvalidOperationException($"{record.Route} has a part this test cannot fill."),
        }))));

        using var request = new HttpRequestMessage(new HttpMethod(route[0]), new Uri(path, UriKind.Relative))
        {
            Content = record.Body(scene),
        };

        using var response = await scene.Intruder.Client.SendAsync(request, scene.CancellationToken);

        return (response.StatusCode, ApiJson.WithoutTraceId(await response.Content.ReadAsStringAsync(scene.CancellationToken)));
    }

    private static string AbsentLike(string id) =>
        Guid.TryParse(id, out _)
            ? Guid.CreateVersion7().ToString()
            : Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(Base64Url.DecodeFromChars(id).Length));
}
