using AskAI.Infrastructure.Audio;
using AskAI.Infrastructure.Chat;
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
        services.AddSingleton<GpuLock>();
        services.AddSingleton<IDocumentIndex>(serviceProvider =>
        {
            return new DocumentIndex(
                serviceProvider.GetRequiredService<AiModels>(),
                serviceProvider.GetRequiredService<GpuLock>(),
                vectorsDirectory);
        });
        services.AddSingleton<IChatEngine, ChatEngine>();
        services.AddSingleton<ISpeechTranscriber, SpeechTranscriber>();

        return services;
    }
}
