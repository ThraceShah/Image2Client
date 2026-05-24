namespace Image2Client.Core.OpenAI;

public sealed record AiModel(string Id, string? OwnedBy = null)
{
    public bool IsImageModel =>
        Id.StartsWith("gpt-image", StringComparison.OrdinalIgnoreCase)
        || Id.Contains("image", StringComparison.OrdinalIgnoreCase);
}

public sealed record GeneratedImage(byte[] Bytes, string MimeType);

public sealed record ImageGenerationRequest(
    string BaseUrl,
    string ApiKey,
    string Model,
    string Prompt,
    string Resolution,
    string Quality,
    bool UseEditMode,
    IReadOnlyList<string> ReferenceImagePaths);
