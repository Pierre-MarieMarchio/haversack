using Haversack.Api.Common.Jobs;
using Haversack.Api.Features.BackgroundJobs.Jobs;
using Haversack.Api.Features.Files.Jobs;
using Haversack.Api.Features.Maintenance.Jobs;
using Haversack.Application.Auth.Features.Accounts.UseCases.Commands.PurgeExpiredPendingRegistrations;
using Haversack.Application.Auth.Features.Accounts.UseCases.Commands.PurgeUnconfirmedAccounts;
using Haversack.Application.Auth.Features.SecurityEvents.UseCases.Commands.PurgeExpiredSecurityEvents;
using Haversack.Application.Auth.Features.Sessions.UseCases.Commands.PurgeExpiredRefreshTokens;
using Haversack.Application.Core.Common.Results;
using Haversack.Application.Core.Features.Maintenance.UseCases.Commands.PurgeExpiredIdempotencyKeys;
using Haversack.Application.Features.Files.UseCases.Commands.InspectDepositedFiles;
using Haversack.Application.Features.Files.UseCases.Commands.PurgeAbandonedRegistrations;
using Haversack.Application.Features.Files.UseCases.Commands.ReclaimOrphanedContent;
using Haversack.Application.Features.Library.UseCases.Commands.CreateMissingStarterFolders;
using Haversack.Application.Features.Library.UseCases.Commands.EraseContentOfVanishedSpaces;
using Mediator;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Haversack.Api.UnitTests.Features.BackgroundJobs.Jobs;

public sealed class BackgroundJobsModuleTests
{
    private static readonly ServiceProviderOptions _strict = new() { ValidateOnBuild = true, ValidateScopes = true };

    [Fact]
    public void Enabled_IsTheDefault_AndStartsEveryJob_UnderStrictContainerValidation()
    {
        var services = Compose([]);

        using var provider = services.BuildServiceProvider(_strict);

        var hosted = provider.GetServices<IHostedService>().Select(service => service.GetType()).ToList();

        hosted.ShouldContain(typeof(MaintenanceBackgroundService));
        hosted.ShouldContain(typeof(IntervalPassBackgroundService<PurgeAbandonedRegistrationsCommand>));
        hosted.ShouldContain(typeof(IntervalPassBackgroundService<ReclaimOrphanedContentCommand>));
        hosted.ShouldContain(typeof(IntervalPassBackgroundService<InspectDepositedFilesCommand>));
    }

    [Fact]
    public void Disabled_StartsNoJob_AndBindsNoJobOption()
    {
        var services = Compose(new Dictionary<string, string?> { ["Jobs:Enabled"] = "false" });

        using var provider = services.BuildServiceProvider(_strict);

        provider.GetServices<IHostedService>().ShouldBeEmpty();

        Type[] jobValidators =
        [
            typeof(IValidateOptions<JobsMaintenanceOptions>),
            typeof(IValidateOptions<JobsFilesOptions>),
        ];

        services.ShouldNotContain(
            descriptor => jobValidators.Contains(descriptor.ServiceType),
            "an instance that only serves HTTP must not be made to validate settings it never reads");
    }

    [Fact]
    public async Task Disabled_StartsWithJobSettingsThatWouldFailValidation()
    {
        using var host = BuildHost(new Dictionary<string, string?>
        {
            ["Jobs:Enabled"] = "false",
            ["Jobs:Maintenance:Interval"] = "00:00:00",
            ["Jobs:Files:InspectDepositedFilesInterval"] = "00:00:01",
        });

        await Should.NotThrowAsync(() => host.StartAsync(TestContext.Current.CancellationToken));
        await host.StopAsync(TestContext.Current.CancellationToken);
    }

    [Theory]
    [InlineData("Jobs:Maintenance:Interval", "00:00:00")]
    [InlineData("Jobs:Files:InspectDepositedFilesInterval", "00:00:01")]
    [InlineData("Jobs:Files:ReclaimOrphanedContentInterval", "00:00:05")]
    [InlineData("Jobs:Files:PurgeAbandonedRegistrationsInterval", "00:00:00")]
    public async Task Enabled_RefusesToStart_OnAnInvalidJobSetting(string key, string value)
    {
        using var host = BuildHost(new Dictionary<string, string?> { [key] = value });

        var failure = await Should.ThrowAsync<OptionsValidationException>(
            () => host.StartAsync(TestContext.Current.CancellationToken));

        failure.Message.ShouldContain(key);
    }

    [Fact]
    public async Task Enabled_RunsOnePassOfEveryJob_IncludingAuthenticationsPurge()
    {
        var idempotency = Substitute.For<ICommandHandler<PurgeExpiredIdempotencyKeysCommand, Result<int>>>();
        var refreshTokens = Substitute.For<ICommandHandler<PurgeExpiredRefreshTokensCommand, Result<int>>>();
        var securityEvents = Substitute.For<ICommandHandler<PurgeExpiredSecurityEventsCommand, Result<int>>>();
        var pendingRegistrations = Substitute.For<ICommandHandler<PurgeExpiredPendingRegistrationsCommand, Result<int>>>();
        var unconfirmedAccounts = Substitute.For<ICommandHandler<PurgeUnconfirmedAccountsCommand, Result<int>>>();
        var abandoned = Substitute.For<ICommandHandler<PurgeAbandonedRegistrationsCommand, Result<int>>>();
        var orphaned = Substitute.For<ICommandHandler<ReclaimOrphanedContentCommand, Result<int>>>();
        var inspection = Substitute.For<ICommandHandler<InspectDepositedFilesCommand, Result<int>>>();
        var missingFolders = Substitute.For<ICommandHandler<CreateMissingStarterFoldersCommand, Result<int>>>();
        var vanishedContent = Substitute.For<ICommandHandler<EraseContentOfVanishedSpacesCommand, Result<int>>>();

        idempotency.Handle(Arg.Any<PurgeExpiredIdempotencyKeysCommand>(), Arg.Any<CancellationToken>()).Returns(Result.Success(0));
        refreshTokens.Handle(Arg.Any<PurgeExpiredRefreshTokensCommand>(), Arg.Any<CancellationToken>()).Returns(Result.Success(0));
        securityEvents.Handle(Arg.Any<PurgeExpiredSecurityEventsCommand>(), Arg.Any<CancellationToken>()).Returns(Result.Success(0));
        pendingRegistrations.Handle(Arg.Any<PurgeExpiredPendingRegistrationsCommand>(), Arg.Any<CancellationToken>()).Returns(Result.Success(0));
        unconfirmedAccounts.Handle(Arg.Any<PurgeUnconfirmedAccountsCommand>(), Arg.Any<CancellationToken>()).Returns(Result.Success(0));
        abandoned.Handle(Arg.Any<PurgeAbandonedRegistrationsCommand>(), Arg.Any<CancellationToken>()).Returns(Result.Success(0));
        orphaned.Handle(Arg.Any<ReclaimOrphanedContentCommand>(), Arg.Any<CancellationToken>()).Returns(Result.Success(0));
        inspection.Handle(Arg.Any<InspectDepositedFilesCommand>(), Arg.Any<CancellationToken>()).Returns(Result.Success(0));
        missingFolders.Handle(Arg.Any<CreateMissingStarterFoldersCommand>(), Arg.Any<CancellationToken>()).Returns(Result.Success(0));
        vanishedContent.Handle(Arg.Any<EraseContentOfVanishedSpacesCommand>(), Arg.Any<CancellationToken>()).Returns(Result.Success(0));

        using var host = BuildHost(
            new Dictionary<string, string?>(),
            services =>
            {
                services.AddScoped<ISender, RoutingSender>();
                services.AddScoped(_ => idempotency);
                services.AddScoped(_ => refreshTokens);
                services.AddScoped(_ => securityEvents);
                services.AddScoped(_ => pendingRegistrations);
                services.AddScoped(_ => unconfirmedAccounts);
                services.AddScoped(_ => abandoned);
                services.AddScoped(_ => orphaned);
                services.AddScoped(_ => inspection);
                services.AddScoped(_ => missingFolders);
                services.AddScoped(_ => vanishedContent);
            });

        await host.StartAsync(TestContext.Current.CancellationToken);

        Func<bool>[] passes =
        [
            () => Received(idempotency),
            () => Received(refreshTokens),
            () => Received(securityEvents),
            () => Received(pendingRegistrations),
            () => Received(unconfirmedAccounts),
            () => Received(abandoned),
            () => Received(orphaned),
            () => Received(inspection),
            () => Received(missingFolders),
            () => Received(vanishedContent),
        ];

        await BackgroundServiceProbe.WaitUntilAsync(
            () => passes.All(pass => pass()),
            "every job to have run its first pass");

        await host.StopAsync(TestContext.Current.CancellationToken);
    }

    private static bool Received<TUseCase>(TUseCase useCase)
        where TUseCase : class =>
        useCase.ReceivedCalls().Any();

    private static ServiceCollection Compose(Dictionary<string, string?> settings)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddBackgroundJobs(configuration);

        return services;
    }

    private static IHost BuildHost(Dictionary<string, string?> settings, Action<IServiceCollection>? configure = null)
    {
        var builder = Microsoft.Extensions.Hosting.Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Configuration.AddInMemoryCollection(settings);
        builder.Services.AddLogging();
        builder.Services.AddBackgroundJobs(builder.Configuration);
        configure?.Invoke(builder.Services);

        return builder.Build();
    }
}
