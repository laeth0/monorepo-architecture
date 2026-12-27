using System.Reflection;
using Application.Interfaces.MarkerInterfaces;
using Microsoft.Extensions.DependencyInjection;

namespace Application;

public static class MarkedServiceRegistration
{
    public static IServiceCollection AddMarkedServices(this IServiceCollection services, Assembly assembly) =>
        services.Scan(scan => scan
            .FromAssemblies(assembly)
            .AddClasses(classes => classes.AssignableTo<ITransientService>(), publicOnly: false)
            .AsSelfWithInterfaces(IsServiceContract)
            .WithTransientLifetime()
            .AddClasses(classes => classes.AssignableTo<IScopedService>(), publicOnly: false)
            .AsSelfWithInterfaces(IsServiceContract)
            .WithScopedLifetime()
            .AddClasses(classes => classes.AssignableTo<ISingletonService>(), publicOnly: false)
            .AsSelfWithInterfaces(IsServiceContract)
            .WithSingletonLifetime());

    private static bool IsServiceContract(Type type) =>
        type != typeof(ITransientService) && type != typeof(IScopedService) && type != typeof(ISingletonService);
}
