using Image2Client.App.Services;
using Image2Client.App.ViewModels;
using Image2Client.Core.Configuration;
using Image2Client.Core.History;
using Image2Client.Core.OpenAI;
using Avalonia.Controls;

namespace Image2Client.Tests.ViewModels;

public sealed class ReferenceImageFlowTests
{
    [Fact]
    public async Task AddReferenceImagePaths_AddsItemAndRemembersFolder()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempRoot);
        var imagePath = Path.Combine(tempRoot, "ref.png");
        await File.WriteAllBytesAsync(imagePath, CreateTinyPngBytes());

        var config = AppConfig.CreateDefault();
        var vm = new MainWindowViewModel(
            new MemoryConfigStore(config),
            new FakeImageClient(),
            new FakeFileDialogService(),
            config,
            new HistoryStore(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))));

        await vm.AddReferenceImagePathsForTestingAsync([imagePath]);

        Assert.Single(vm.ReferenceImages);
        Assert.Equal("ref.png", vm.ReferenceImages[0].FileName);
        Assert.Equal(tempRoot, config.LastImageFolder);

        Directory.Delete(tempRoot, recursive: true);
    }

    private static byte[] CreateTinyPngBytes()
    {
        const string png =
            "iVBORw0KGgoAAAANSUhEUgAAABAAAAAQCAYAAAAf8/9hAAAAIklEQVR42mP8z8Dwn4ECwESJ5lEDRg0YNWDUgFEDBgD5Ph1h2mC4GQAAAABJRU5ErkJggg==";
        return Convert.FromBase64String(png);
    }

    private sealed class MemoryConfigStore(AppConfig config) : IConfigStore
    {
        public Task<AppConfig> LoadAsync(CancellationToken cancellationToken = default) => Task.FromResult(config);
        public Task SaveAsync(AppConfig config, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeImageClient : IOpenAiImageClient
    {
        public Task<IReadOnlyList<AiModel>> GetModelsAsync(string baseUrl, string apiKey, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<AiModel>>([]);

        public Task<GeneratedImage> GenerateAsync(ImageGenerationRequest request, CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();
    }

    private sealed class FakeFileDialogService : IFileDialogService
    {
        public Task<IReadOnlyList<string>> PickReferenceImagesAsync(Window owner, string? startFolder, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<string>>([]);

        public Task<string?> SaveImageAsync(Window owner, byte[] bytes, string defaultExtension, CancellationToken cancellationToken = default) =>
            Task.FromResult<string?>(null);
    }
}
