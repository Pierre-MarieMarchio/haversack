using Haversack.Api.Features.Maintenance.Jobs;

namespace Haversack.Api.Features.Library.Jobs;

internal sealed class LibraryJobsOptions
{
    public const string SectionName = JobsMaintenanceOptions.SectionName;

    public bool CreateMissingStarterFoldersEnabled { get; set; } = true;

    public bool EraseContentOfVanishedSpacesEnabled { get; set; } = true;
}
