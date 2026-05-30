using System.Text.Json;
using System.Text.Json.Serialization;
using Image2Client.Core.Configuration;
using Image2Client.Core.History;
using Image2Client.Core.OpenAI;

namespace Image2Client.Core.Json;

[JsonSerializable(typeof(AppConfig))]
[JsonSerializable(typeof(AiModel))]
[JsonSerializable(typeof(OpenAiImageClient.ImageGenerationPayload))]
[JsonSerializable(typeof(OpenAiImageClient.ModelListResponse))]
[JsonSerializable(typeof(OpenAiImageClient.ImageResponse))]
[JsonSerializable(typeof(HistoryEntry))]
[JsonSerializable(typeof(List<HistoryEntry>))]
[JsonSourceGenerationOptions(
    JsonSerializerDefaults.Web,
    WriteIndented = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
public sealed partial class AppJsonContext : JsonSerializerContext;
