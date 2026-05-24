using System.Net;
using System.Text;
using Image2Client.Core.OpenAI;

namespace Image2Client.Tests.OpenAI;

public sealed class OpenAiImageClientTests
{
    [Fact]
    public async Task GetModelsAsync_ParsesModels()
    {
        using var http = new HttpClient(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""
            {"data":[{"id":"gpt-image-1","owned_by":"openai"},{"id":"text-model"}]}
            """)
        }));
        var client = new OpenAiImageClient(http);

        var models = await client.GetModelsAsync("https://example.test", "key");

        Assert.Equal(["gpt-image-1", "text-model"], models.Select(m => m.Id).ToArray());
        Assert.True(models[0].IsImageModel);
    }

    [Fact]
    public async Task GenerateAsync_PostsGenerationsAndDecodesBase64()
    {
        var bytes = Encoding.UTF8.GetBytes("fake image");
        using var http = new HttpClient(new StubHandler(request =>
        {
            Assert.Equal("/v1/images/generations", request.RequestUri!.AbsolutePath);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent($$"""{"data":[{"b64_json":"{{Convert.ToBase64String(bytes)}}" }]}""")
            };
        }));
        var client = new OpenAiImageClient(http);

        var image = await client.GenerateAsync(new ImageGenerationRequest(
            "https://example.test",
            "key",
            "gpt-image-1",
            "hello",
            "auto",
            "auto",
            true,
            []));

        Assert.Equal(bytes, image.Bytes);
    }

    [Fact]
    public async Task GenerateAsync_WithReferenceImages_PostsEditsWithImageArrayFields()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempRoot);
        var first = Path.Combine(tempRoot, "first.png");
        var second = Path.Combine(tempRoot, "second.png");
        await File.WriteAllBytesAsync(first, [1, 2, 3]);
        await File.WriteAllBytesAsync(second, [4, 5, 6]);
        var bytes = Encoding.UTF8.GetBytes("fake image");

        using var http = new HttpClient(new StubHandler(request =>
        {
            Assert.Equal("/v1/images/edits", request.RequestUri!.AbsolutePath);
            Assert.NotNull(request.Content);
            var body = request.Content!.ReadAsStringAsync().GetAwaiter().GetResult();
            Assert.Equal(2, CountOccurrences(body, "name=\"image[]\""));
            Assert.DoesNotContain("name=\"image\"", body);
            Assert.DoesNotContain("name=\"response_format\"", body);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent($$"""{"data":[{"b64_json":"{{Convert.ToBase64String(bytes)}}" }]}""")
            };
        }));
        var client = new OpenAiImageClient(http);

        var image = await client.GenerateAsync(new ImageGenerationRequest(
            "https://example.test",
            "key",
            "gpt-image-1",
            "hello",
            "1024x1024",
            "high",
            true,
            [first, second]));

        Assert.Equal(bytes, image.Bytes);
        Directory.Delete(tempRoot, recursive: true);
    }

    [Fact]
    public async Task GenerateAsync_WithGptImage2ReferenceImages_PostsGenerationImageUrls()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempRoot);
        var reference = Path.Combine(tempRoot, "ref.png");
        await File.WriteAllBytesAsync(reference, [1, 2, 3]);
        var bytes = Encoding.UTF8.GetBytes("fake image");

        using var http = new HttpClient(new StubHandler(request =>
        {
            Assert.Equal("/v1/images/generations", request.RequestUri!.AbsolutePath);
            Assert.NotNull(request.Content);
            var body = request.Content!.ReadAsStringAsync().GetAwaiter().GetResult();
            Assert.Contains("\"image_urls\"", body);
            Assert.Contains("\"reference_images\"", body);
            Assert.Contains("data:image/png;base64,AQID", body);
            Assert.Contains("primary visual and structural source", body);
            Assert.DoesNotContain("response_format", body);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent($$"""{"data":[{"b64_json":"{{Convert.ToBase64String(bytes)}}" }]}""")
            };
        }));
        var client = new OpenAiImageClient(http);

        var image = await client.GenerateAsync(new ImageGenerationRequest(
            "https://example.test",
            "key",
            "gpt-image-2",
            "hello",
            "1024x1024",
            "high",
            true,
            [reference]));

        Assert.Equal(bytes, image.Bytes);
        Directory.Delete(tempRoot, recursive: true);
    }

    [Fact]
    public async Task GenerateAsync_WithReferenceImagesAndEditModeOff_PostsGenerationImageUrls()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempRoot);
        var reference = Path.Combine(tempRoot, "ref.png");
        await File.WriteAllBytesAsync(reference, [1, 2, 3]);
        var bytes = Encoding.UTF8.GetBytes("fake image");

        using var http = new HttpClient(new StubHandler(request =>
        {
            Assert.Equal("/v1/images/generations", request.RequestUri!.AbsolutePath);
            var body = request.Content!.ReadAsStringAsync().GetAwaiter().GetResult();
            Assert.Contains("\"image_urls\"", body);
            Assert.DoesNotContain("name=\"image[]\"", body);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent($$"""{"data":[{"b64_json":"{{Convert.ToBase64String(bytes)}}" }]}""")
            };
        }));
        var client = new OpenAiImageClient(http);

        var image = await client.GenerateAsync(new ImageGenerationRequest(
            "https://example.test",
            "key",
            "gpt-image-1",
            "hello",
            "1024x1024",
            "high",
            false,
            [reference]));

        Assert.Equal(bytes, image.Bytes);
        Directory.Delete(tempRoot, recursive: true);
    }


    [Fact]
    public async Task GenerateAsync_ThrowsReadableError()
    {
        using var http = new HttpClient(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.BadRequest)
        {
            Content = new StringContent("""{"error":{"message":"bad size"}}""")
        }));
        var client = new OpenAiImageClient(http);

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => client.GenerateAsync(new ImageGenerationRequest(
            "https://example.test",
            "key",
            "gpt-image-1",
            "hello",
            "not-a-size",
            "auto",
            true,
            [])));

        Assert.Contains("bad size", ex.Message);
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> handle) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(handle(request));
    }

    private static int CountOccurrences(string value, string pattern)
    {
        var count = 0;
        var index = 0;
        while ((index = value.IndexOf(pattern, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += pattern.Length;
        }

        return count;
    }
}
