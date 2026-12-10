using AskAI.Infrastructure.Documents;
using AskAI.Infrastructure.Shared.Ai;
using Microsoft.Extensions.DependencyInjection;

namespace AskAI.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string uploadsPath, string vectorsPath, AiSettings aiSettings)
    {
        var uploadsDirectory = Path.GetFullPath(uploadsPath);
        var vectorsDirectory = Path.GetFullPath(vectorsPath);

        services.AddSingleton(new DocumentFileStorage(uploadsDirectory));

        services.AddSingleton(aiSettings);
        services.AddSingleton<AiModels>();
        services.AddSingleton<IDocumentIndex>(serviceProvider =>
        {
            return new DocumentIndex(serviceProvider.GetRequiredService<AiModels>(), vectorsDirectory);
        });

        return services;
    }
}
