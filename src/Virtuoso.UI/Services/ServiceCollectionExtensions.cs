namespace Virtuoso.UI.Services;

using Microsoft.Extensions.DependencyInjection;
using Virtuoso.Core.Persistence;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddVirtuosoServices(this IServiceCollection services)
    {
        services.AddSingleton<ISettingsStore, JsonSettingsStore>();
        services.AddSingleton<IProfileStore, JsonProfileStore>();
        services.AddSingleton<ILibraryStore, JsonLibraryStore>();
        services.AddSingleton<AppState>();
        return services;
    }
}
