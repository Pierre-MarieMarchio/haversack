using Haversack.Application.Core.Common.Events;
using Haversack.Application.Features.Library.Services;
using Haversack.Application.Features.Library.Services.Consumers.SpaceCreated;
using Haversack.Domain.Features.Spaces.Model.Events;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Haversack.Application.UnitTests.Features.Library.Services.Consumers.SpaceCreated;

public sealed class CreateStarterFoldersOnSpaceCreatedConsumerTests
{
    private readonly IStarterFolderService _starterFolders = Substitute.For<IStarterFolderService>();

    [Fact]
    public void TheConsumer_IsRegisteredForItsEvent()
    {
        var services = new ServiceCollection();
        services.AddApplicationModule(new ConfigurationBuilder().Build());

        services.ShouldContain(descriptor =>
            descriptor.ServiceType == typeof(IDomainEventConsumer<SpaceCreatedDomainEvent>)
            && descriptor.ImplementationType == typeof(CreateStarterFoldersOnSpaceCreatedConsumer));
    }

    [Fact]
    public async Task AMissingEvent_IsRefused()
    {
        var consumer = new CreateStarterFoldersOnSpaceCreatedConsumer(_starterFolders);

        await Should.ThrowAsync<ArgumentNullException>(() => consumer.ConsumeAsync(null!, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ACreatedSpace_IsGivenItsStarterFolders()
    {
        var created = new SpaceCreatedDomainEvent(Guid.CreateVersion7(), DateTimeOffset.UnixEpoch);

        await new CreateStarterFoldersOnSpaceCreatedConsumer(_starterFolders)
            .ConsumeAsync(created, TestContext.Current.CancellationToken);

        await _starterFolders.Received(1).CreateForSpaceAsync(created.SpaceId, Arg.Any<CancellationToken>());
    }
}
