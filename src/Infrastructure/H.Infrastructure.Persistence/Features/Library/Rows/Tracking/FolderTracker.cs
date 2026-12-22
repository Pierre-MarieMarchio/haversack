using Haversack.Domain.Features.Library.Model.Entities;
using Haversack.Infrastructure.Core.Common.Saving.Tracking;
using Haversack.Infrastructure.Persistence.Features.Library.Rows.Mapping;
using Haversack.Infrastructure.Persistence.Features.Library.Rows.Models;

namespace Haversack.Infrastructure.Persistence.Features.Library.Rows.Tracking;

internal sealed class FolderTracker(IFolderMapper mapper)
    : AggregateTracker<Folder, FolderRecord>(record => record.Version, mapper.WriteTo);
