using Haversack.Domain.Features.Library.Model.Entities;
using Haversack.Infrastructure.Persistence.Features.Library.Rows.Models;

namespace Haversack.Infrastructure.Persistence.Features.Library.Rows.Mapping;

internal interface IFolderMapper
{
    Folder ToAggregate(FolderRecord record);

    FolderRecord ToNewRecord(Folder aggregate);

    void WriteTo(Folder aggregate, FolderRecord record);
}
