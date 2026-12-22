using Haversack.Domain.Features.Spaces.Model.Entities;
using Haversack.Infrastructure.Core.Common.Saving.Tracking;
using Haversack.Infrastructure.Persistence.Features.Spaces.Rows.Mapping;
using Haversack.Infrastructure.Persistence.Features.Spaces.Rows.Models;

namespace Haversack.Infrastructure.Persistence.Features.Spaces.Rows.Tracking;

internal sealed class SpaceTracker(ISpaceMapper mapper)
    : AggregateTracker<Space, SpaceRecord>(record => record.Version, mapper.WriteTo);
