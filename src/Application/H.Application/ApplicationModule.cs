using FluentValidation;
using Haversack.Application.Core;
using Haversack.Application.Features.Files.Configuration.Options;
using Haversack.Application.Features.Spaces.Configuration.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Haversack.Application;

public static class ApplicationModule
{
    public static IServiceCollection AddApplicationModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<SpacesOptions>()
            .Bind(configuration.GetSection(SpacesOptions.SectionName))
            .ValidateOnStart();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<SpacesOptions>, SpacesOptionsValidator>());

        var assembly = typeof(ApplicationModule).Assembly;

        services.AddValidatorsFromAssembly(assembly, ServiceLifetime.Scoped, includeInternalTypes: true);
        services.AddUseCasePipeline();

        services.AddOptions<FilesOptions>()
            .Bind(configuration.GetSection(FilesOptions.SectionName))
            .ValidateOnStart();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<FilesOptions>, FilesOptionsValidator>());

        return services
            .AddFeatureServices(typeof(ApplicationCoreModule).Assembly)
            .AddFeatureServices(assembly);
    }
}
