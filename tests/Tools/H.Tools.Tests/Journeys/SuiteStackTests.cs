using Haversack.Tools.Journeys;
using Shouldly;
using Xunit;

namespace Haversack.Tools.Tests.Journeys;

public sealed class SuiteStackTests
{
    private const string _publishAddress = "${STACK_PUBLISH_ADDRESS:-127.0.0.1}:";
    private const string _publishedPrefix = _publishAddress + "${";

    // Started only with the sonar profile, which the journeys' stack never starts.
    private const string _sonarQube = _publishAddress + "9111:9000";

    [Fact]
    public void EveryPortTheRepositorysStackPublishes_IsNamedByAVariableWithADefault()
    {
        SuiteStack.ComposeFiles(Repository.Root)
            .SelectMany(File.ReadLines)
            .Where(line => line.Contains(_publishAddress, StringComparison.Ordinal))
            .Where(line => !line.Contains(_publishedPrefix, StringComparison.Ordinal) && !line.Contains(_sonarQube, StringComparison.Ordinal))
            .Select(line => line.Trim())
            .ShouldBeEmpty(
                "The journeys' stack moves a published port through its variable's default, \"${<NAME>_PORT:-<port>}\": " +
                "a port written another way stays on the development stack's, and the two stacks cannot run side by side.");
    }

    [Fact]
    public void EveryPortTheRepositorysStackPublishes_MovesOffTheDevelopmentStacksPort()
    {
        var published = PublishedPorts();

        published.ShouldNotBeEmpty("The Compose files publish the API's port; a read that finds none is broken.");

        var moved = SuiteStack.Environment(Repository.Root);

        published
            .Where(port => !moved.TryGetValue(port.Key, out string? value) || value == port.Value || published.ContainsValue(value))
            .Select(port => port.Key)
            .ShouldBeEmpty(
                "Each port the stack publishes is one a development stack holds too: the journeys' stack publishes it " +
                "elsewhere, or the two stacks cannot run side by side.");
    }

    [Fact]
    public void TheStoragesPublicEndpoint_FollowsTheObjectStore()
    {
        var moved = SuiteStack.Environment(Repository.Root);

        moved["STORAGE_PUBLIC_ENDPOINT"].ShouldBe(
            $"http://localhost:{moved["OBJECT_STORE_HOST_PORT"]}",
            "every upload URL is signed for this endpoint: left on the development stack's port, the suite would " +
            "deposit its files in the development stack's storage.");
    }

    [Fact]
    public void EveryExampleValueNamingAPublishedPortOnTheLoopback_Follows()
    {
        var published = PublishedPorts();
        var moved = SuiteStack.Environment(Repository.Root);

        var naming = File.ReadLines(Path.Combine(Repository.Root, ".env.example"))
            .Where(line => !line.StartsWith('#') && line.Contains('='))
            .Select(line => line.Split('=', 2))
            .Where(pair => published.Values.Any(port => pair[1].Contains($"localhost:{port}", StringComparison.Ordinal) || pair[1].Contains($"127.0.0.1:{port}", StringComparison.Ordinal)))
            .ToDictionary(pair => pair[0], pair => pair[1]);

        naming.ShouldContainKey("RESET_PASSWORD_URL", "the example names the API's port in its mail links; a read that misses it is broken.");

        naming
            .Where(value => !moved.TryGetValue(value.Key, out string? suite) || suite == value.Value)
            .Select(value => value.Key)
            .ShouldBeEmpty(
                "Each of these values names a port of the development stack: left there, the journeys' stack would send its " +
                "links, or sign its uploads, for the development stack.");
    }

    [Theory]
    [InlineData("172.30.0.0/24", "172.30.1.0/24")]
    [InlineData("10.0.0.0/16", "10.1.0.0/16")]
    [InlineData("192.168.4.16/28", "192.168.4.32/28")]
    public void AFixedSubnet_TakesTheNextBlockOfItsSize(string development, string suite) =>
        SuiteStack.Environment([ASubnet(development)])
            .ShouldBe(new Dictionary<string, string> { ["STACK_BACKEND_SUBNET"] = suite });

    [Fact]
    public void TheRepositorysBackendNetwork_IsMoved() =>
        SuiteStack.Environment(Repository.Root).ShouldContainKey(
            "STACK_BACKEND_SUBNET",
            "the backend network has a fixed subnet, which two stacks cannot share: Docker refuses the second one.");

    [Fact]
    public void TheSubnetTheApiTrustsToRelay_IsTheBackendNetworks()
    {
        string compose = File.ReadAllText(Path.Combine(Repository.Root, "docker-compose.yml"));
        string subnet = compose.Split('\n').Single(line => line.TrimStart().StartsWith("- subnet:", StringComparison.Ordinal)).Split("subnet:")[1].Trim();

        compose.Split('\n')
            .Where(line => line.Contains("KnownNetworks", StringComparison.Ordinal))
            .Select(line => line.Split(':', 2)[1].Trim())
            .ShouldAllBe(
                trusted => trusted == subnet,
                "the API trusts the backend network to relay: named apart, the suite's stack would trust a subnet it no longer has.");
    }

    [Theory]
    [InlineData("172.30.0.5/24")]
    [InlineData("255.255.255.0/24")]
    public void ASubnetThatStartsNoBlockOrHasNoneAfterIt_IsRefused(string subnet) =>
        Should.Throw<InvalidOperationException>(() => SuiteStack.Environment([ASubnet(subnet)])).Message.ShouldContain(subnet);

    [Fact]
    public void TheComposeFilesRead_AreEveryComposeFileOfTheRepository()
    {
        string[] skipped = ["node_modules", "bin", "obj", ".git"];
        var found = Directory.EnumerateFiles(Repository.Root, "*compose*.yml", SearchOption.AllDirectories)
            .Where(file => !Path.GetRelativePath(Repository.Root, file).Split(Path.DirectorySeparatorChar).Intersect(skipped).Any());

        SuiteStack.ComposeFiles(Repository.Root).Select(Path.GetFullPath).Order(StringComparer.Ordinal)
            .ShouldBe(found.Select(Path.GetFullPath).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void AnExampleValue_IsTheOneMoved()
    {
        var moved = SuiteStack.Environment(
            [
                """
                x-host-environment:
                  ResetUrl: ${RESET_PASSWORD_URL:-http://localhost:8080/reset-password}
                services:
                  api:
                    ports:
                      - "${STACK_PUBLISH_ADDRESS:-127.0.0.1}:${API_HOST_PORT:-8080}:8080"
                """,
            ],
            new Dictionary<string, string>
            {
                ["API_HOST_PORT"] = "8081",
                ["RESET_PASSWORD_URL"] = "http://localhost:8081/account/reset",
            });

        moved.ShouldBe(new Dictionary<string, string>
        {
            ["API_HOST_PORT"] = "18081",
            ["RESET_PASSWORD_URL"] = "http://localhost:18081/account/reset",
        });
    }

    [Fact]
    public void APortAddedToCompose_MovesWithoutBeingNamedAnywhere()
    {
        var moved = SuiteStack.Environment(
        [
            """
            services:
              radar:
                ports:
                  - "${STACK_PUBLISH_ADDRESS:-127.0.0.1}:${RADAR_HOST_PORT:-7070}:8080"
            """,
        ]);

        moved.ShouldBe(new Dictionary<string, string> { ["RADAR_HOST_PORT"] = "17070" });
    }

    [Fact]
    public void ADefaultNamingAPublishedPortOnLocalhost_Follows_AndAnInternalOneStays()
    {
        var moved = SuiteStack.Environment(
        [
            """
            x-host-environment:
              ResetUrl: ${RESET_PASSWORD_URL:-http://localhost:8080/reset-password}
              Smtp: ${EMAIL_PORT:-1025}
              Storage: ${STORAGE_ENDPOINT:-http://objectstore:9000}
              Elsewhere: ${ELSEWHERE_URL:-http://localhost:5555/}
            services:
              api:
                ports:
                  - "${STACK_PUBLISH_ADDRESS:-127.0.0.1}:${API_HOST_PORT:-8080}:8080"
              mail:
                ports:
                  - "${STACK_PUBLISH_ADDRESS:-127.0.0.1}:${MAIL_SMTP_PORT:-1025}:1025"
              objectstore:
                ports:
                  - "${STACK_PUBLISH_ADDRESS:-127.0.0.1}:${OBJECT_STORE_HOST_PORT:-9000}:9000"
            """,
        ]);

        moved.ShouldBe(new Dictionary<string, string>
        {
            ["API_HOST_PORT"] = "18080",
            ["MAIL_SMTP_PORT"] = "11025",
            ["OBJECT_STORE_HOST_PORT"] = "19000",
            ["RESET_PASSWORD_URL"] = "http://localhost:18080/reset-password",
        });
    }

    [Fact]
    public void AValueNamingTwoPublishedPorts_FollowsBoth() =>
        SuiteStack.Environment(
        [
            """
            x-host-environment:
              Next: ${NEXT_URL:-http://localhost:8080/a?next=http://localhost:4200}
            services:
              api:
                ports:
                  - "${STACK_PUBLISH_ADDRESS:-127.0.0.1}:${API_HOST_PORT:-8080}:8080"
              app:
                ports:
                  - "${STACK_PUBLISH_ADDRESS:-127.0.0.1}:${WEB_APP_HOST_PORT:-4200}:8080"
            """,
        ])["NEXT_URL"].ShouldBe("http://localhost:18080/a?next=http://localhost:14200");

    [Fact]
    public void APortTheEnvironmentDefines_IsKept_AndTheValuesNamingItFollowIt()
    {
        var moved = SuiteStack.Environment(
            [
                """
                x-host-environment:
                  ResetUrl: ${RESET_PASSWORD_URL:-http://localhost:8080/reset-password}
                services:
                  api:
                    ports:
                      - "${STACK_PUBLISH_ADDRESS:-127.0.0.1}:${API_HOST_PORT:-8080}:8080"
                networks:
                  backend:
                    ipam:
                      config:
                        - subnet: ${STACK_BACKEND_SUBNET:-172.30.0.0/24}
                """,
            ],
            defined: new Dictionary<string, string> { ["API_HOST_PORT"] = "7000", ["STACK_BACKEND_SUBNET"] = "10.99.0.0/24" });

        moved.ShouldBe(new Dictionary<string, string> { ["RESET_PASSWORD_URL"] = "http://localhost:7000/reset-password" });
    }

    [Fact]
    public void APortWithNoRoomForTheOffset_IsRefused()
    {
        SuiteStack.Environment([APublishedPort(55535)])["RADAR_HOST_PORT"].ShouldBe("65535");

        var refusal = Should.Throw<InvalidOperationException>(() => SuiteStack.Environment([APublishedPort(55536)]));
        refusal.Message.ShouldContain("RADAR_HOST_PORT");
        refusal.Message.ShouldContain("below 55536");
    }

    [Fact]
    public void APortThatStartsAnother_LeavesTheOtherWhole() =>
        SuiteStack.Environment(
        [
            """
            x-host-environment:
              Url: ${A_URL:-http://localhost:8080/x}
            services:
              landing:
                ports:
                  - "${STACK_PUBLISH_ADDRESS:-127.0.0.1}:${WEB_PORT:-80}:8080"
              api:
                ports:
                  - "${STACK_PUBLISH_ADDRESS:-127.0.0.1}:${API_HOST_PORT:-8080}:8080"
            """,
        ])["A_URL"].ShouldBe("http://localhost:18080/x");

    [Fact]
    public void AHostThatOnlyEndsInLocalhost_IsNotFollowed() =>
        SuiteStack.Environment(
        [
            """
            x-host-environment:
              Url: ${C_URL:-http://notlocalhost:8080/x}
            services:
              api:
                ports:
                  - "${STACK_PUBLISH_ADDRESS:-127.0.0.1}:${API_HOST_PORT:-8080}:8080"
            """,
        ]).ShouldNotContainKey("C_URL");

    [Fact]
    public void AValueNamingAPublishedPortOnTheLoopbackAddress_Follows_AndAnInternalHostInItStays() =>
        SuiteStack.Environment(
        [
            """
            x-host-environment:
              Url: ${B_URL:-http://127.0.0.1:8080/a?b=http://objectstore:8080}
            services:
              api:
                ports:
                  - "${STACK_PUBLISH_ADDRESS:-127.0.0.1}:${API_HOST_PORT:-8080}:8080"
            """,
        ])["B_URL"].ShouldBe("http://127.0.0.1:18080/a?b=http://objectstore:8080");

    [Fact]
    public void EverySubnetTheRepositorysStackFixes_IsNamedByAVariableWithADefault() =>
        SuiteStack.ComposeFiles(Repository.Root)
            .SelectMany(File.ReadLines)
            .Where(line => line.Contains("subnet:", StringComparison.Ordinal))
            .Where(line => !line.Split("subnet:")[1].Trim().StartsWith("${", StringComparison.Ordinal))
            .Select(line => line.Trim())
            .ShouldBeEmpty(
                "The journeys' stack moves a fixed subnet through its variable's default, \"${<NAME>:-<subnet>}\": a subnet " +
                "written another way stays on the development stack's, and Docker refuses the second stack.");

    [Fact]
    public void TheRepositorysInternalAddresses_StayInternal()
    {
        var moved = SuiteStack.Environment(Repository.Root);

        moved.ShouldNotContainKey("STORAGE_ENDPOINT");
        moved.ShouldNotContainKey("EMAIL_PORT");
    }

    [Fact]
    public void TheExamplesValues_AreTheOnesMoved()
    {
        string folder = Directory.CreateTempSubdirectory("suite-stack-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(folder, "docker-compose.yml"), """
                x-host-environment:
                  ResetUrl: ${RESET_PASSWORD_URL:-http://localhost:8080/reset-password}
                services:
                  api:
                    ports:
                      - "${STACK_PUBLISH_ADDRESS:-127.0.0.1}:${API_HOST_PORT:-8080}:8080"
                networks:
                  backend:
                    ipam:
                      config:
                        - subnet: ${STACK_BACKEND_SUBNET:-172.30.0.0/24}
                """);
            File.WriteAllLines(Path.Combine(folder, ".env.example"),
            [
                "# API_HOST_PORT=9999",
                "API_HOST_PORT =8081",
                "RESET_PASSWORD_URL=http://localhost:8081/r?a=b ",
                "STACK_BACKEND_SUBNET=10.0.0.0/16",
            ]);

            SuiteStack.Environment(folder).ShouldBe(new Dictionary<string, string>
            {
                ["API_HOST_PORT"] = "18081",
                ["RESET_PASSWORD_URL"] = "http://localhost:18081/r?a=b",
                ["STACK_BACKEND_SUBNET"] = "10.1.0.0/16",
            });
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private static Dictionary<string, string> PublishedPorts() =>
        SuiteStack.ComposeFiles(Repository.Root)
            .SelectMany(File.ReadLines)
            .Where(line => line.Contains(_publishedPrefix, StringComparison.Ordinal))
            .Select(line => line[(line.IndexOf(_publishedPrefix, StringComparison.Ordinal) + _publishedPrefix.Length)..].Split('}')[0].Split(":-"))
            .ToDictionary(variable => variable[0], variable => variable[1]);

    private static string APublishedPort(int port) =>
        $"      - \"${{STACK_PUBLISH_ADDRESS:-127.0.0.1}}:${{RADAR_HOST_PORT:-{port}}}:8080\"";

    private static string ASubnet(string subnet) => $"        - subnet: ${{STACK_BACKEND_SUBNET:-{subnet}}}";
}
