using System.Buffers.Text;
using System.Net;
using System.Net.Http.Json;
using Haversack.Api.Features.Auth.Contracts.Requests;
using Haversack.Api.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace Haversack.Api.IntegrationTests.Auth;

public sealed class PasskeyRemovalTests(ApiFixture fixture) : IntegrationTestBase(fixture), IDeclaresForeignRecords
{
    public static IEnumerable<ForeignRecord> ForeignRecords =>
    [
        new("POST api/v{version:apiVersion}/auth/passkeys/{credentialId}/remove", GiveTheOwnerAPasskeyAsync, IsStillListedAsync)
        {
            Body = scene => JsonContent.Create(new RemovePasskeyRequest(scene.Intruder.User.Password, TwoFactorCode: null)),
            AbsentId = () => Base64Url.EncodeToString(Guid.CreateVersion7().ToByteArray()),
        },
    ];

    [Fact]
    public async Task RemovingAPasskey_EndsEveryOtherSessionButSparesTheCallersOwn()
    {
        var (client, user, session) = await SignInAsync();

        var otherDevice = CreateClient();
        var otherTokens = await LoginAsync(otherDevice, user);

        byte[] credentialId = [1, 2, 3, 4, 5, 6, 7, 8];
        await PasskeyTestSupport.SeedAsync(
            Fixture, session.UserId, AcceptingPasskeyHandler.APasskey(credentialId), TestToken);

        using var removed = await PasskeyTestSupport.RemoveAsync(
            client, Base64Url.EncodeToString(credentialId), user.Password, TestToken);
        removed.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        using var after = await client.GetAsync(new Uri($"{AuthRoute}/me", UriKind.Relative), TestToken);
        after.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        after.Headers.GetValues(ApiFactory.AuthFailureHeader)
            .ShouldContain("This token's security stamp is no longer valid.");

        using var refreshed = await client.PostAsJsonAsync(
            $"{AuthRoute}/refresh",
            new RefreshAccessTokenRequest(session.Tokens.RefreshToken),
            TestToken);
        refreshed.StatusCode.ShouldBe(HttpStatusCode.OK);

        using var otherRefreshed = await otherDevice.PostAsJsonAsync(
            $"{AuthRoute}/refresh",
            new RefreshAccessTokenRequest(otherTokens.RefreshToken),
            TestToken);
        otherRefreshed.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await ApiJson.ReadProblemAsync(otherRefreshed, TestToken)).Code.ShouldBe("auth.refreshToken.invalid");
    }

    [Fact]
    public async Task RemovingAPasskeyTheAccountDoesNotHold_EndsNoSession()
    {
        var (client, user, _) = await SignInAsync();

        var otherDevice = CreateClient();
        var otherTokens = await LoginAsync(otherDevice, user);

        using var removed = await PasskeyTestSupport.RemoveAsync(
            client, Base64Url.EncodeToString([9, 9, 9]), user.Password, TestToken);
        removed.StatusCode.ShouldBe(HttpStatusCode.NotFound);

        using var after = await client.GetAsync(new Uri($"{AuthRoute}/me", UriKind.Relative), TestToken);
        after.StatusCode.ShouldBe(HttpStatusCode.OK);

        using var otherRefreshed = await otherDevice.PostAsJsonAsync(
            $"{AuthRoute}/refresh",
            new RefreshAccessTokenRequest(otherTokens.RefreshToken),
            TestToken);
        otherRefreshed.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private static async Task<string> GiveTheOwnerAPasskeyAsync(ForeignRecordScene scene)
    {
        byte[] credentialId = Guid.CreateVersion7().ToByteArray();

        await PasskeyTestSupport.SeedAsync(
            scene.Fixture,
            scene.Owner.Session.UserId,
            AcceptingPasskeyHandler.APasskey(credentialId),
            scene.CancellationToken);

        return Base64Url.EncodeToString(credentialId);
    }

    private static async Task<bool> IsStillListedAsync(ForeignRecordScene scene, string credentialId) =>
        (await PasskeyTestSupport.ListAsync(scene.Owner.Client, scene.CancellationToken))
            .Any(passkey => passkey.Id == credentialId);
}
