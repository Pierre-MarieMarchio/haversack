using Haversack.Api.Common.Jobs;
using Haversack.Api.Features.Maintenance.Jobs;
using Haversack.Application.Features.Library.UseCases.Commands.CreateMissingStarterFolders;
using Haversack.Application.Features.Library.UseCases.Commands.EraseFoldersOfVanishedSpaces;
using Microsoft.Extensions.Options;

namespace Haversack.Api.Features.Library.Jobs;

internal sealed class LibraryJobs : IFeatureJobs
{
    public void Add(IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<LibraryJobsOptions>()
            .Bind(configuration.GetSection(LibraryJobsOptions.SectionName));

        services.AddMaintenanceTask<CreateMissingStarterFoldersCommand>(
            "missing starter folders",
            "A space left without its starter folders, because it predates them or their creation "
            + "failed, keeps none: the space creation event is the only other thing that makes them.",
            provider => provider.GetRequiredService<IOptions<LibraryJobsOptions>>()
                .Value.CreateMissingStarterFoldersEnabled);

        services.AddMaintenanceTask<EraseFoldersOfVanishedSpacesCommand>(
            "folders of vanished spaces",
            "Folders and documents of a space that no longer exists stay where they are.",
            provider => provider.GetRequiredService<IOptions<LibraryJobsOptions>>()
                .Value.EraseFoldersOfVanishedSpacesEnabled);
    }
}
