using Haversack.Domain.Features.Library.Model.Entities;

namespace Haversack.Domain.Features.Library.Repositories;

public interface IDocumentRepository
{
    void Add(Document aggregate);
}
