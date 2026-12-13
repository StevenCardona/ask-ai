using System.Diagnostics;
using LMKit.Global;
using LMKit.Model;
using Microsoft.Extensions.Logging;

namespace AskAI.Infrastructure.Shared.Ai;

/// <summary>
/// The LM-Kit models of the application, loaded once at startup and shared by every request.
/// The first run downloads the model files to LM-Kit's model folder (%LOCALAPPDATA%); later runs load them from there.
/// </summary>
public sealed class AiModels : IDisposable
{
    public AiModels(AiSettings aiSettings, ILogger<AiModels> logger)
    {
        Runtime.Initialize();
        logger.LogInformation("LM-Kit {Version} backend {Backend} (GPU support: {HasGpuSupport}).", Runtime.Version, Runtime.Backend, Runtime.HasGpuSupport);

        EmbeddingModel = LoadModel(aiSettings.EmbeddingModel, null, logger);
        ChatModel = LoadModel(aiSettings.ChatModel, aiSettings.ChatModelGpuLayers, logger);
        SpeechModel = LoadModel(aiSettings.SpeechModel, null, logger);
    }

    /// <summary>Generates the answers.</summary>
    public LM ChatModel { get; }

    /// <summary>Turns text into vectors for document search.</summary>
    public LM EmbeddingModel { get; }

    /// <summary>Whisper model for voice dictation (speech to text).</summary>
    public LM SpeechModel { get; }

    public void Dispose()
    {
        ChatModel.Dispose();
        EmbeddingModel.Dispose();
        SpeechModel.Dispose();
    }

    private static LM LoadModel(string modelId, int? gpuLayers, ILogger logger)
    {
        var loadStopwatch = Stopwatch.StartNew();
        var deviceConfiguration = new LM.DeviceConfiguration();
        if (gpuLayers is not null)
        {
            deviceConfiguration.GpuLayerCount = gpuLayers.Value;
        }

        var model = LM.LoadFromModelID(modelId, deviceConfiguration: deviceConfiguration);

        logger.LogInformation(
            "Loaded model {ModelId} in {Seconds:F1}s ({GpuLayers}/{TotalLayers} layers on GPU).",
            modelId,
            loadStopwatch.Elapsed.TotalSeconds,
            model.GpuLayerCount,
            model.LayerCount);

        return model;
    }
}
