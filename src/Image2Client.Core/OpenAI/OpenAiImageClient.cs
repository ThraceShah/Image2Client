using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Image2Client.Core.Configuration;
using Image2Client.Core.Json;

namespace Image2Client.Core.OpenAI;

public interface IOpenAiImageClient
{
    Task<IReadOnlyList<AiModel>> GetModelsAsync(string baseUrl, string apiKey, CancellationToken cancellationToken = default);
    Task<GeneratedImage> GenerateAsync(ImageGenerationRequest request, CancellationToken cancellationToken = default);
}

public sealed class OpenAiImageClient : IOpenAiImageClient
{
    private readonly HttpClient _httpClient;

    public OpenAiImageClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<IReadOnlyList<AiModel>> GetModelsAsync(string baseUrl, string apiKey, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, BuildUri(baseUrl, "/v1/models"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        EnsureSuccess(response, body);

        var models = JsonSerializer.Deserialize(body, AppJsonContext.Default.ModelListResponse);
        return models?.Data
                   ?.Where(m => !string.IsNullOrWhiteSpace(m.Id))
                   .Select(m => new AiModel(m.Id!, m.OwnedBy))
                   .OrderBy(m => m.Id, StringComparer.OrdinalIgnoreCase)
                   .ToList()
               ?? [];
    }

    public async Task<GeneratedImage> GenerateAsync(ImageGenerationRequest request, CancellationToken cancellationToken = default)
    {
        if (request.ReferenceImagePaths.Count > 0
            && (!request.UseEditMode || request.Model.StartsWith("gpt-image-2", StringComparison.OrdinalIgnoreCase)))
        {
            return await GenerateWithReferenceUrlsAsync(request, cancellationToken);
        }

        var path = request.ReferenceImagePaths.Count > 0 ? "/v1/images/edits" : "/v1/images/generations";
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, BuildUri(request.BaseUrl, path));
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", request.ApiKey);
        httpRequest.Content = request.ReferenceImagePaths.Count > 0
            ? CreateMultipartContent(request)
            : CreateJsonContent(request);

        using var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        EnsureSuccess(response, body);

        var generation = JsonSerializer.Deserialize(body, AppJsonContext.Default.ImageResponse)
            ?? throw new InvalidOperationException("The image service returned an empty response.");

        var first = generation.Data.FirstOrDefault()
            ?? throw new InvalidOperationException("The image service did not return an image.");

        if (!string.IsNullOrWhiteSpace(first.B64Json))
        {
            return new GeneratedImage(Convert.FromBase64String(first.B64Json), "image/png");
        }

        if (!string.IsNullOrWhiteSpace(first.Url))
        {
            var bytes = await _httpClient.GetByteArrayAsync(first.Url, cancellationToken);
            return new GeneratedImage(bytes, GuessMimeType(first.Url));
        }

        throw new InvalidOperationException("The image service response did not include b64_json or url data.");
    }

    private async Task<GeneratedImage> GenerateWithReferenceUrlsAsync(ImageGenerationRequest request, CancellationToken cancellationToken)
    {
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, BuildUri(request.BaseUrl, "/v1/images/generations"));
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", request.ApiKey);
        httpRequest.Content = CreateJsonContentWithReferenceImages(request);

        using var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        EnsureSuccess(response, body);

        var generation = JsonSerializer.Deserialize(body, AppJsonContext.Default.ImageResponse)
            ?? throw new InvalidOperationException("The image service returned an empty response.");

        var first = generation.Data.FirstOrDefault()
            ?? throw new InvalidOperationException("The image service did not return an image.");

        if (!string.IsNullOrWhiteSpace(first.B64Json))
        {
            return new GeneratedImage(Convert.FromBase64String(first.B64Json), "image/png");
        }

        if (!string.IsNullOrWhiteSpace(first.Url))
        {
            var bytes = await _httpClient.GetByteArrayAsync(first.Url, cancellationToken);
            return new GeneratedImage(bytes, GuessMimeType(first.Url));
        }

        throw new InvalidOperationException("The image service response did not include b64_json or url data.");
    }

    private static StringContent CreateJsonContent(ImageGenerationRequest request)
    {
        var payload = new ImageGenerationPayload
        {
            Model = request.Model,
            Prompt = request.Prompt,
            N = 1,
            ResponseFormat = "b64_json",
            Size = request.Resolution == "auto" ? null : request.Resolution,
            Quality = request.Quality == "auto" ? null : request.Quality
        };

        return new StringContent(JsonSerializer.Serialize(payload, AppJsonContext.Default.ImageGenerationPayload), Encoding.UTF8, "application/json");
    }

    private static StringContent CreateJsonContentWithReferenceImages(ImageGenerationRequest request)
    {
        var payload = new ImageGenerationPayload
        {
            Model = request.Model,
            Prompt = StrengthenReferencePrompt(request.Prompt),
            N = 1,
            Size = request.Resolution == "auto" ? null : request.Resolution,
            Quality = request.Quality == "auto" ? null : request.Quality,
            ImageUrls = request.ReferenceImagePaths.Select(ToDataUrl).ToList(),
            ReferenceImages = request.ReferenceImagePaths.Select(ToDataUrl).ToList()
        };

        return new StringContent(JsonSerializer.Serialize(payload, AppJsonContext.Default.ImageGenerationPayload), Encoding.UTF8, "application/json");
    }

    private static MultipartFormDataContent CreateMultipartContent(ImageGenerationRequest request)
    {
        var content = new MultipartFormDataContent
        {
            { new StringContent(request.Model), "model" },
            { new StringContent(request.Prompt), "prompt" },
            { new StringContent("1"), "n" }
        };

        if (request.Resolution != "auto")
        {
            content.Add(new StringContent(request.Resolution), "size");
        }

        if (request.Quality != "auto")
        {
            content.Add(new StringContent(request.Quality), "quality");
        }

        for (var index = 0; index < request.ReferenceImagePaths.Count; index++)
        {
            var path = request.ReferenceImagePaths[index];
            var bytes = File.ReadAllBytes(path);
            var image = new ByteArrayContent(bytes);
            image.Headers.ContentType = new MediaTypeHeaderValue(GuessMimeType(path));
            content.Add(image, "image[]", Path.GetFileName(path));
        }

        return content;
    }

    private static Uri BuildUri(string baseUrl, string path)
    {
        var normalized = UrlUtilities.NormalizeBaseUrl(baseUrl);
        return new Uri(normalized + path);
    }

    private static void EnsureSuccess(HttpResponseMessage response, string body)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var message = TryReadErrorMessage(body) ?? body;
        if (string.IsNullOrWhiteSpace(message))
        {
            message = response.ReasonPhrase ?? "Request failed.";
        }

        throw new HttpRequestException($"AI service returned {(int)response.StatusCode}: {message}");
    }

    private static string? TryReadErrorMessage(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("error", out var error))
            {
                if (error.ValueKind == JsonValueKind.Object && error.TryGetProperty("message", out var message))
                {
                    return message.GetString();
                }

                if (error.ValueKind == JsonValueKind.String)
                {
                    return error.GetString();
                }
            }
        }
        catch (JsonException)
        {
        }

        return null;
    }

    public static string GuessMimeType(string pathOrUrl)
    {
        var ext = Path.GetExtension(pathOrUrl.Split('?')[0]).ToLowerInvariant();
        return ext switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".webp" => "image/webp",
            _ => "image/png"
        };
    }

    public sealed class ImageGenerationPayload
    {
        public string Model { get; set; } = "";
        public string Prompt { get; set; } = "";
        public int N { get; set; } = 1;
        [JsonPropertyName("image_urls")]
        public List<string>? ImageUrls { get; set; }
        [JsonPropertyName("reference_images")]
        public List<string>? ReferenceImages { get; set; }
        [JsonPropertyName("response_format")]
        public string? ResponseFormat { get; set; }
        public string? Size { get; set; }
        public string? Quality { get; set; }
    }

    public sealed class ModelListResponse
    {
        public List<ModelDto> Data { get; set; } = [];
    }

    public sealed class ModelDto
    {
        public string? Id { get; set; }
        [JsonPropertyName("owned_by")]
        public string? OwnedBy { get; set; }
    }

    public sealed class ImageResponse
    {
        public List<ImageDto> Data { get; set; } = [];
    }

    public sealed class ImageDto
    {
        [JsonPropertyName("b64_json")]
        public string? B64Json { get; set; }
        public string? Url { get; set; }
    }

    private static string ToDataUrl(string path)
    {
        var bytes = File.ReadAllBytes(path);
        return $"data:{GuessMimeType(path)};base64,{Convert.ToBase64String(bytes)}";
    }

    private static string StrengthenReferencePrompt(string prompt) =>
        "Use the provided reference image(s) as the primary visual and structural source. " +
        "Preserve the reference layout, information density, hierarchy, and major visible elements unless the user explicitly asks to change them. " +
        prompt;
}
