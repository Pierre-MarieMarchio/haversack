using System.Net;
using System.Net.Http.Json;
using Haversack.Api.Features.Spaces.Contracts.Requests;
using Haversack.Api.Features.Spaces.Contracts.Responses;
using Haversack.Api.IntegrationTests.Infrastructure;
using Haversack.Application.Core.Common.Ports;
using Haversack.Application.Core.Common.Results;
using Haversack.Application.Features.Library.Ports.FolderQueries;
using Haversack.Application.Features.Library.UseCases.Commands.CreateMissingStarterFolders;
using Haversack.Application.Features.Library.UseCases.Commands.EraseContentOfVanishedSpaces;
using Haversack.Application.Features.Spaces.Ports.SpaceDirectory;
using Haversack.Presentation.Core.Common.Jobs;
using Mediator;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Shouldly;
using Xunit;

namespace Haversack.Api.IntegrationTests.Features.Library;

public sealed class FolderRepairPassTests(ApiFixture fixture) : IntegrationTestBase(fixture)
{
    private static readonly Guid _firstSpace = new("00000000-0000-7000-8000-000000000001");
    private static readonly Guid _secondSpace = new("00000000-0000-7000-8000-000000000002");
    private static readonly Guid _thirdSpace = new("00000000-0000-7000-8000-000000000003");

    [Fact]
    public async Task ASpaceThatNeverAnnouncedItself_GetsOneSetOfFolders_HoweverOftenThePassRuns()
    {
        await InsertSpaceAsync(_firstSpace);
        (await CountFoldersOfAsync(_firstSpace)).ShouldBe(0);

        await RunAsync(new CreateMissingStarterFoldersCommand());
        (await CountFoldersOfAsync(_firstSpace)).ShouldBe(5);

        await RunAsync(new CreateMissingStarterFoldersCommand());
        (await CountFoldersOfAsync(_firstSpace)).ShouldBe(5);
    }

    [Fact]
    public async Task ASpaceThatHasAFolderButNotTheUnsortedOne_GetsTheStarterFoldersBesideIt()
    {
        await InsertSpaceAsync(_firstSpace);
        await Database.ExecuteAsync(
            $"""
            INSERT INTO library."Folders" ("Id", "SpaceId", "Name", "CreatedAt")
            VALUES ('{Guid.CreateVersion7()}', '{_firstSpace}', 'Lieux', now())
            """,
            TestToken);

        await RunAsync(new CreateMissingStarterFoldersCommand());

        (await CountFoldersOfAsync(_firstSpace)).ShouldBe(6);
    }

    [Fact]
    public async Task ASpaceWhoseFoldersCannotBeSaved_IsLogged_AndTheNextOneStillGetsItsOwn()
    {
        await InsertSpaceAsync(_firstSpace);
        await InsertSpaceAsync(_secondSpace);
        await Database.ExecuteAsync(
            $"""ALTER TABLE library."Folders" ADD CONSTRAINT "CK_Test_RefusedSpace" CHECK ("SpaceId" <> '{_firstSpace}')""",
            TestToken);

        try
        {
            await RunAsync(new CreateMissingStarterFoldersCommand());
        }
        finally
        {
            await Database.ExecuteAsync(
                """ALTER TABLE library."Folders" DROP CONSTRAINT "CK_Test_RefusedSpace" """,
                CancellationToken.None);
        }

        (await CountFoldersOfAsync(_secondSpace)).ShouldBe(5);
        (await CountFoldersOfAsync(_firstSpace)).ShouldBe(0);
        Fixture.Logs.Snapshot().ShouldContain(record =>
            record.Level == LogLevel.Error && record.Message.Contains(_firstSpace.ToString(), StringComparison.Ordinal));
    }

    [Fact]
    public async Task AStarterFolderTheGameMasterDeleted_IsNotCreatedAgain()
    {
        var (client, _, _) = await SignInAsync();
        var spaceId = await CreateSpaceAsync(client);
        await Database.ExecuteAsync(
            $"""DELETE FROM library."Folders" WHERE "SpaceId" = '{spaceId}' AND "Origin" = 'NOTES'""",
            TestToken);

        await RunAsync(new CreateMissingStarterFoldersCommand());

        (await CountFoldersOfAsync(spaceId)).ShouldBe(4);
    }

    [Fact]
    public async Task TheFoldersOfAVanishedSpace_AreErased_AndThoseOfALivingSpaceStay()
    {
        var (client, _, _) = await SignInAsync();
        var living = await CreateSpaceAsync(client);
        var vanished = await CreateSpaceAsync(client);
        await Database.ExecuteAsync($"""DELETE FROM spaces."Spaces" WHERE "Id" = '{vanished}'""", TestToken);
        (await CountFoldersOfAsync(vanished)).ShouldBe(5);

        await RunAsync(new EraseContentOfVanishedSpacesCommand());

        (await CountFoldersOfAsync(vanished)).ShouldBe(0);
        (await CountFoldersOfAsync(living)).ShouldBe(5);
    }

    [Fact]
    public async Task ASpaceTheDatabaseRefusesToErase_IsLogged_TheNextOneIsErased_AndNothingStaysPendingInThePassScope()
    {
        await InsertSpaceAsync(_firstSpace);
        await InsertSpaceAsync(_secondSpace);
        await RunAsync(new CreateMissingStarterFoldersCommand());
        await Database.ExecuteAsync("""DELETE FROM spaces."Spaces" """, TestToken);
        await Database.ExecuteAsync(
            $"""
            CREATE TABLE library."Test_HeldFolders" ("FolderId" uuid NOT NULL REFERENCES library."Folders" ("Id"));
            INSERT INTO library."Test_HeldFolders"
            SELECT "Id" FROM library."Folders" WHERE "SpaceId" = '{_firstSpace}' LIMIT 1;
            """,
            TestToken);

        try
        {
            await using var scope = Fixture.Factory.Services
                .GetRequiredService<IServiceScopeFactory>()
                .CreateBackgroundScope();

            var run = await scope.ServiceProvider.GetRequiredService<ISender>()
                .Send(new EraseContentOfVanishedSpacesCommand(), TestToken);

            run.Value.ShouldBe(5);
            await Should.NotThrowAsync(() =>
                scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(TestToken));
        }
        finally
        {
            await Database.ExecuteAsync("""DROP TABLE library."Test_HeldFolders" """, CancellationToken.None);
        }

        (await CountFoldersOfAsync(_firstSpace)).ShouldBe(5);
        (await CountFoldersOfAsync(_secondSpace)).ShouldBe(0);
        Fixture.Logs.Snapshot().ShouldContain(record =>
            record.Level == LogLevel.Error && record.Message.Contains(_firstSpace.ToString(), StringComparison.Ordinal));
    }

    [Fact]
    public async Task TheSpaces_AreListedInBatches_EachResumingAfterTheLast()
    {
        await InsertSpaceAsync(_thirdSpace);
        await InsertSpaceAsync(_firstSpace);
        await InsertSpaceAsync(_secondSpace);
        await using var scope = Fixture.Factory.Services.CreateAsyncScope();
        var directory = scope.ServiceProvider.GetRequiredService<ISpaceDirectory>();

        (await directory.ListIdsAsync(after: null, limit: 2, TestToken)).ShouldBe([_firstSpace, _secondSpace]);
        (await directory.ListIdsAsync(_secondSpace, limit: 2, TestToken)).ShouldBe([_thirdSpace]);
    }

    [Fact]
    public async Task TheSpacesNamedByFolders_AreListedOnce_InBatchesEachResumingAfterTheLast()
    {
        await InsertSpaceAsync(_thirdSpace);
        await InsertSpaceAsync(_firstSpace);
        await InsertSpaceAsync(_secondSpace);
        await RunAsync(new CreateMissingStarterFoldersCommand());
        await using var scope = Fixture.Factory.Services.CreateAsyncScope();
        var folders = scope.ServiceProvider.GetRequiredService<IFolderQueries>();

        (await folders.ListSpaceIdsAsync(after: null, limit: 2, TestToken)).ShouldBe([_firstSpace, _secondSpace]);
        (await folders.ListSpaceIdsAsync(_secondSpace, limit: 2, TestToken)).ShouldBe([_thirdSpace]);
    }

    private static async Task<Guid> CreateSpaceAsync(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync(
            "/api/v1/spaces",
            new CreateSpaceRequest("Alpha", null, null, "CAMPAIGN"),
            TestToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        return (await ApiJson.ReadAsync<SpaceResponse>(response, TestToken)).Id;
    }

    private Task InsertSpaceAsync(Guid spaceId) =>
        Database.ExecuteAsync(
            $"""
            INSERT INTO spaces."Spaces" ("Id", "OwnerId", "Name", "Type", "CreatedAt")
            VALUES ('{spaceId}', '{Guid.CreateVersion7()}', 'Alpha', 'CAMPAIGN', now())
            """,
            TestToken);

    private async Task RunAsync(ICommand<Result<int>> pass)
    {
        await using var scope = Fixture.Factory.Services.CreateAsyncScope();

        var run = await scope.ServiceProvider.GetRequiredService<ISender>().Send(pass, TestToken);

        run.IsSuccess.ShouldBeTrue();
    }

    private Task<int> CountFoldersOfAsync(Guid spaceId) =>
        Database.CountAsync($"""SELECT COUNT(*) FROM library."Folders" WHERE "SpaceId" = '{spaceId}'""", TestToken);
}
