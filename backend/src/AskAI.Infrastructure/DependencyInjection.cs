using AskAI.Infrastructure.Documents;
using Microsoft.Extensions.DependencyInjection;

namespace AskAI.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string uploadsPath)
    {
        var uploadsDirectory = Path.GetFullPath(uploadsPath);
        services.AddSingleton(new DocumentFileStorage(uploadsDirectory));

        return services;
    }
}
