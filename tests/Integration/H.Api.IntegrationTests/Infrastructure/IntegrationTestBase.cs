using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Haversack.Api.Features.Auth.Contracts.Requests;
using Haversack.Api.Features.Auth.Contracts.Responses;
using Haversack.Api.IntegrationTests.Auth;
using Haversack.Application.Core.Features.OrphanedUserData.UseCases.Commands.SweepOrphanedUserData;
using Haversack.Infrastructure.Auth.Features.Accounts.Configuration.Seeding;
using Haversack.Infrastructure.InMemory.Common.Email;
using Mediator;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Shouldly;
using Xunit;

namespace Haversack.Api.IntegrationTests.Infrastructure;

public sealed record TestUser(string Email, string Password);

public sealed record TestSession(Guid UserId, TokenResponse Tokens);

public sealed record PendingRegistration(TestUser User, string RegistrationId);

[Collection(ApiCollectionDefinition.Name)]
public abstract class IntegrationTestBase : IAsyncLifetime
{
    protected const string ValidPassword = "Integration!Test1";

    protected const string AuthRoute = "/api/v1/auth";

    protected const string ProtectedRoute = AuthRoute + "/me";

    private static int _clientAddressCounter;

    private readonly List<HttpClient> _clients = [];

    protected IntegrationTestBase(ApiFixture fixture) => Fixture = fixture;

    protected ApiFixture Fixture { get; }

    protected FakeTimeProvider Clock => Fixture.Clock;

    protected RecordedEmails Emails => Fixture.Emails;

    protected TestDatabase Database => Fixture.Database;

    protected static CancellationToken TestToken => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await Database.ResetAsync(TestToken);
        await Fixture.SettleMailAsync();

        Emails.Clear();
        Fixture.Logs.Clear();
        Fixture.DomainEvents.Clear();

        var now = DateTimeOffset.UtcNow;
        Clock.AdjustTime(new DateTimeOffset(
            now.Ticks - (now.Ticks % TimeSpan.TicksPerMillisecond),
            TimeSpan.Zero));
    }

    public ValueTask DisposeAsync()
    {
        foreach (var client in _clients)
        {
            client.Dispose();
        }

        _clients.Clear();
        GC.SuppressFinalize(this);

        return ValueTask.CompletedTask;
    }

    protected HttpClient CreateClient() => CreateClientWithAddress(NextClientAddress());

    protected HttpClient CreateClientWithAddress(string address) => Tracked(Fixture.Factory.CreateClient(), address);

    protected HttpClient CreateProbeClient() => Tracked(Fixture.ProbeHost.CreateClient(), NextClientAddress());

    private static string NextClientAddress()
    {
        int index = Interlocked.Increment(ref _clientAddressCounter);

        return string.Create(CultureInfo.InvariantCulture, $"10.10.{(index / 250) % 250}.{(index % 250) + 1}");
    }

    private HttpClient Tracked(HttpClient client, string address)
    {
        client.DefaultRequestHeaders.Add(TestClientAddressStartupFilter.HeaderName, address);

        _clients.Add(client);

        return client;
    }


    protected async Task<TestUser> RegisterConfirmedUserAsync(HttpClient client, string? label = null)
    {
        var (user, tokens) = await RegisterAndVerifyAsync(client, label);

        using var response = await client.PostAsJsonAsync(
            $"{AuthRoute}/logout",
            new LogoutRequest(tokens.RefreshToken),
            TestToken);

        if (response.StatusCode != HttpStatusCode.NoContent)
        {
            throw new InvalidOperationException(
                $"Ending the session {user.Email} verified in failed with {(int)response.StatusCode}: " +
                await response.Content.ReadAsStringAsync(TestToken));
        }

        return user;
    }

    private async Task<(TestUser User, TokenResponse Tokens)> RegisterAndVerifyAsync(HttpClient client, string? label)
    {
        ArgumentNullException.ThrowIfNull(client);

        var registration = await StartRegistrationAsync(client, label);
        string code = ReadRegistrationCode(await RequireLastEmailToAsync(registration.User.Email));

        using var response = await client.PostAsJsonAsync(
            $"{AuthRoute}/register/verify",
            new VerifyRegistrationRequest(registration.RegistrationId, code),
            TestToken);

        if (response.StatusCode != HttpStatusCode.OK)
        {
            throw new InvalidOperationException(
                $"Verifying {registration.User.Email} failed with {(int)response.StatusCode}: " +
                await response.Content.ReadAsStringAsync(TestToken));
        }

        var tokens = (await ApiJson.ReadAsync<LoginResponse>(response, TestToken) as LoginResponse.Authenticated)?.Tokens
            ?? throw new InvalidOperationException($"Verifying {registration.User.Email} did not sign it in.");

        return (registration.User, tokens);
    }

    protected static async Task<PendingRegistration> StartRegistrationAsync(
        HttpClient client,
        string? label = null,
        string? email = null,
        string password = ValidPassword)
    {
        ArgumentNullException.ThrowIfNull(client);

        string suffix = Guid.NewGuid().ToString("N")[..12];
        var request = new RegisterRequest(email ?? $"{label ?? "user"}-{suffix}@integration.test", password);

        using var response = await client.PostAsJsonAsync($"{AuthRoute}/register", request, TestToken);

        if (response.StatusCode != HttpStatusCode.Accepted)
        {
            throw new InvalidOperationException(
                $"Registering {request.Email} failed with {(int)response.StatusCode}: " +
                await response.Content.ReadAsStringAsync(TestToken));
        }

        var pending = await ApiJson.ReadAsync<RegisterResponse>(response, TestToken);

        return new PendingRegistration(new TestUser(request.Email, password), pending.RegistrationId);
    }

    protected static async Task<TokenResponse> LoginAsync(HttpClient client, TestUser user)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(user);

        using var response = await client.PostAsJsonAsync(
            $"{AuthRoute}/login",
            new LoginRequest(user.Email, user.Password),
            TestToken);

        if (response.StatusCode != HttpStatusCode.OK)
        {
            throw new InvalidOperationException(
                $"Logging {user.Email} in failed with {(int)response.StatusCode}: " +
                await response.Content.ReadAsStringAsync(TestToken));
        }

        return (await ApiJson.ReadAsync<LoginResponse>(response, TestToken) as LoginResponse.Authenticated)?.Tokens
            ?? throw new InvalidOperationException($"Logging {user.Email} in did not produce a token pair.");
    }

    protected async Task<(HttpClient Client, TestUser User, TestSession Session)> SignInAsync(string? label = null)
    {
        var client = CreateClient();
        var (user, tokens) = await RegisterAndVerifyAsync(client, label);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.AccessToken);

        return (client, user, new TestSession(await ReadOwnUserIdAsync(client), tokens));
    }

    protected async Task<(HttpClient Client, TestUser User, TestSession Session)> SignInAsAdministratorAsync()
    {
        var (client, user, session) = await SignInAsync();

        await AccountTestSupport.GrantRoleAsync(Fixture, session.UserId, IdentityRoles.Administrator, TestToken);

        var tokens = await LoginAsync(client, user);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.AccessToken);

        return (client, user, session with { Tokens = tokens });
    }

    protected static async Task DeleteAccountAsync((HttpClient Client, TestUser User, TestSession Session) caller)
    {
        using var response = await caller.Client.PostAsJsonAsync(
            $"{AuthRoute}/delete-account",
            new DeleteMyAccountRequest(caller.User.Password, TwoFactorCode: null),
            TestToken);

        if (response.StatusCode != HttpStatusCode.NoContent)
        {
            throw new InvalidOperationException(
                $"Deleting the account of {caller.User.Email} failed with {(int)response.StatusCode}: " +
                await response.Content.ReadAsStringAsync(TestToken));
        }
    }

    protected async Task SweepOrphanedUserDataAsync()
    {
        await using var scope = Fixture.Factory.Services.CreateAsyncScope();

        var swept = await scope.ServiceProvider.GetRequiredService<ISender>()
            .Send(new SweepOrphanedUserDataCommand(), TestToken);

        swept.IsSuccess.ShouldBeTrue();
    }

    protected static async Task<Guid> ReadOwnUserIdAsync(HttpClient client)
    {
        ArgumentNullException.ThrowIfNull(client);

        using var response = await client.GetAsync(new Uri($"{AuthRoute}/me", UriKind.Relative), TestToken);

        if (response.StatusCode != HttpStatusCode.OK)
        {
            response.Headers.TryGetValues(ApiFactory.AuthFailureHeader, out var why);

            throw new InvalidOperationException(
                $"Reading the caller's own profile failed with {(int)response.StatusCode}: " +
                await response.Content.ReadAsStringAsync(TestToken) +
                $" | {ApiFactory.AuthFailureHeader}: {string.Join("; ", why ?? [])}");
        }

        return (await ApiJson.ReadAsync<CurrentUserResponse>(response, TestToken)).UserId;
    }

    protected async Task<SentEmail> RequireLastEmailToAsync(string recipient)
    {
        await Fixture.SettleMailAsync();

        return Emails.LastTo(recipient)
            ?? throw new InvalidOperationException(
                $"No email was recorded for '{recipient}'. Recorded: " +
                string.Join(", ", Emails.Snapshot().Select(sent => sent.Recipient)));
    }

    protected static string ReadRegistrationCode(SentEmail email)
    {
        ArgumentNullException.ThrowIfNull(email);

        const string marker = "<p class=\"code\">";

        int start = email.HtmlBody.IndexOf(marker, StringComparison.Ordinal);
        if (start < 0)
        {
            throw new InvalidOperationException($"No code in the registration email: {email.HtmlBody}");
        }

        start += marker.Length;

        return email.HtmlBody[start..email.HtmlBody.IndexOf('<', start)].Trim();
    }

    protected static (string Email, string Token) ReadEmailLink(SentEmail email)
    {
        ArgumentNullException.ThrowIfNull(email);

        const string marker = "href=\"";

        int start = email.HtmlBody.IndexOf(marker, StringComparison.Ordinal);
        if (start < 0)
        {
            throw new InvalidOperationException($"No link in the email: {email.HtmlBody}");
        }

        start += marker.Length;
        int end = email.HtmlBody.IndexOf('"', start);
        string href = WebUtility.HtmlDecode(email.HtmlBody[start..end]);
        string fragment = new Uri(href, UriKind.Absolute).Fragment.TrimStart('#');

        string? address = null;
        string? token = null;

        foreach (string pair in fragment.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            int separator = pair.IndexOf('=', StringComparison.Ordinal);
            if (separator < 0)
            {
                continue;
            }

            string name = pair[..separator];
            string value = Uri.UnescapeDataString(pair[(separator + 1)..]);

            if (string.Equals(name, "email", StringComparison.Ordinal))
            {
                address = value;
            }
            else if (string.Equals(name, "token", StringComparison.Ordinal))
            {
                token = value;
            }
        }

        return (
            address ?? throw new InvalidOperationException($"No email in the link fragment: {fragment}"),
            token ?? throw new InvalidOperationException($"No token in the link fragment: {fragment}"));
    }

}
