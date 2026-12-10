using AskAI.Infrastructure.Documents;
using AskAI.Infrastructure.Shared.Ai;
using Microsoft.Extensions.DependencyInjection;

namespace AskAI.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string uploadsPath, AiSettings aiSettings)
    {
        var uploadsDirectory = Path.GetFullPath(uploadsPath);
        services.AddSingleton(new DocumentFileStorage(uploadsDirectory));

        services.AddSingleton(aiSettings);
        services.AddSingleton<AiModels>();

        return services;
    }
}
