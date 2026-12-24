using Haversack.Api.IntegrationTests.Infrastructure;
using Haversack.Domain.Features.Library.Model.Entities;
using Haversack.Domain.Features.Library.Repositories;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Haversack.Api.IntegrationTests.Features.Library;

internal sealed class HeldDocumentRepository(IDocumentRepository documents, Rendezvous rendezvous)
    : IDocumentRepository
{
    public static void HoldEveryReadUntil(IServiceCollection services, Rendezvous rendezvous)
    {
        var repository = services.Single(descriptor => descriptor.ServiceType == typeof(IDocumentRepository))
            .ImplementationType!;

        services.Replace(ServiceDescriptor.Scoped<IDocumentRepository>(provider => new HeldDocumentRepository(
            (IDocumentRepository)ActivatorUtilities.CreateInstance(provider, repository),
            rendezvous)));
    }

    public async Task<Document?> GetAsync(
        Guid spaceId,
        Guid documentId,
        CancellationToken cancellationToken = default)
    {
        var document = await documents.GetAsync(spaceId, documentId, cancellationToken);
        await rendezvous.ArriveAsync(cancellationToken);

        return document;
    }

    public Task<int> RemoveForSpacesAsync(
        IReadOnlyList<Guid> spaceIds,
        CancellationToken cancellationToken = default) =>
        documents.RemoveForSpacesAsync(spaceIds, cancellationToken);

    public void Add(Document aggregate) => documents.Add(aggregate);
}
