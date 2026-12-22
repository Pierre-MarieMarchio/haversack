using System.Net;
using System.Net.Sockets;
using Haversack.DocsSite;
using Shouldly;
using Xunit;

namespace Haversack.Tools.Tests.DocsSite;

public sealed class PreviewServerTests : IDisposable
{
    private readonly string _above = Directory.CreateTempSubdirectory("preview-server-").FullName;
    private readonly string _site;
    private readonly HttpClient _client;
    private readonly Task _server;

    public PreviewServerTests()
    {
        _site = Path.Combine(_above, "site");
        Directory.CreateDirectory(Path.Combine(_site, "guides"));
        File.WriteAllText(Path.Combine(_site, "index.html"), "home");
        File.WriteAllText(Path.Combine(_site, "guides", "index.html"), "guides");
        File.WriteAllText(Path.Combine(_site, "guides", "page.html"), "page");

        int port = FreePort();
        // The server has no way to stop: it lives until the test process ends.
        _server = PreviewServer.RunAsync(_site, port);
        _client = new HttpClient { BaseAddress = new Uri($"http://localhost:{port}"), Timeout = TimeSpan.FromSeconds(10) };
    }

    public void Dispose()
    {
        _client.Dispose();
        Directory.Delete(_above, recursive: true);
    }

    [Theory]
    [InlineData("/", "home")]
    [InlineData("/guides", "guides")]
    [InlineData("/guides/page.html", "page")]
    public async Task AnAddressOfTheSite_IsServedWithItsFile(string address, string content)
    {
        using HttpResponseMessage response = await GetAsync(address);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldBe(content);
    }

    [Fact]
    public async Task AFileBesideTheSite_AnswersNotFound()
    {
        await File.WriteAllTextAsync(Path.Combine(_above, "neighbour.html"), "neighbour", TestContext.Current.CancellationToken);

        using HttpResponseMessage response = await GetAsync("/..%2fneighbour.html");

        response.RequestMessage!.RequestUri!.AbsolutePath.ShouldBe("/..%2fneighbour.html");
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        using HttpResponseMessage present = await GetAsync("/index.html");
        present.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task AFileAddedToTheSiteAfterTheServerStarted_AnswersNotFound()
    {
        await File.WriteAllTextAsync(Path.Combine(_site, "late.html"), "late", TestContext.Current.CancellationToken);

        using HttpResponseMessage response = await GetAsync("/late.html");

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        using HttpResponseMessage present = await GetAsync("/index.html");
        present.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task AFileRemovedFromTheSiteAfterTheServerStarted_AnswersNotFound_AndTheServerStillServes()
    {
        File.Delete(Path.Combine(_site, "guides", "page.html"));

        using HttpResponseMessage response = await GetAsync("/guides/page.html");
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);

        using HttpResponseMessage present = await GetAsync("/index.html");
        present.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private static int FreePort()
    {
        using var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();

        return ((IPEndPoint)probe.LocalEndpoint).Port;
    }

    private async Task<HttpResponseMessage> GetAsync(string address)
    {
        // Without this, a server that failed to start would leave the request to whatever else holds the port.
        if (_server.IsCompleted)
            await _server;

        return await _client.GetAsync(address, TestContext.Current.CancellationToken);
    }
}
