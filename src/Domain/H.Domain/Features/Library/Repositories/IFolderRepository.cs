using Haversack.Domain.Features.Library.Model.Entities;

namespace Haversack.Domain.Features.Library.Repositories;

public interface IFolderRepository
{
    void Add(Folder aggregate);
}
