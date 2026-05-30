using Avalonia.Controls;
using Image2Client.App.Services;
using Image2Client.App.ViewModels;
using Image2Client.Core.Configuration;
using Image2Client.Core.History;
using Image2Client.Core.OpenAI;

namespace Image2Client.Tests.ViewModels;

public sealed class GroupPreferencePersistenceTests
{
    [Fact]
    public async Task RefreshAndSwitchGroups_KeepModelsAndResolutionsPerGroup()
    {
        var config = new AppConfig();
        var first = new ConnectionGroup
        {
            Id = "first",
            Name = "First",
            BaseUrl = "https://first.example",
            ApiKey = "sk-first",
            SelectedModel = "gpt-image-1",
            SelectedResolution = "1024x1024",
            SelectedQuality = "high",
            CustomResolutions = ["2048x2048"],
            AvailableModels = [new AiModel("gpt-image-1", "test")]
        };
        var second = new ConnectionGroup
        {
            Id = "second",
            Name = "Second",
            BaseUrl = "https://second.example",
            ApiKey = "sk-second",
            SelectedModel = "gpt-image-2",
            SelectedResolution = "1536x1024",
            SelectedQuality = "low",
            CustomResolutions = ["3072x1024"],
            AvailableModels = [new AiModel("gpt-image-2", "test"), new AiModel("text-model", "test")]
        };
        config.Groups = [first, second];
        config.CurrentGroupId = first.Id;

        var store = new MemoryConfigStore(config);
        var client = new FakeImageClient([new AiModel("gpt-image-1.5", "test"), new AiModel("gpt-image-2", "test")]);
        var vm = new MainWindowViewModel(store, client, new FakeFileDialogService(), config,
            new HistoryStore(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))));

        Assert.Equal("gpt-image-1", vm.SelectedModel?.Id);
        Assert.Contains(vm.ResolutionOptions, x => x.Value == "2048x2048");

        vm.CustomResolution = "1792x1024";
        vm.AddCustomResolutionCommand.Execute(null);
        Assert.Contains("1792x1024", first.CustomResolutions);
        Assert.DoesNotContain("1792x1024", second.CustomResolutions);

        await vm.RefreshModelsForTestingAsync();
        Assert.Contains(first.AvailableModels, m => m.Id == "gpt-image-1.5");
        Assert.Contains(first.AvailableModels, m => m.Id == "gpt-image-2");
        Assert.DoesNotContain(second.AvailableModels, m => m.Id == "gpt-image-1.5");

        vm.SelectedGroup = vm.Groups.Single(g => g.Id == second.Id);
        Assert.Equal("gpt-image-2", vm.SelectedModel?.Id);
        Assert.Equal("1536x1024", vm.SelectedResolution);
        Assert.Equal("low", vm.SelectedQualityOption?.Value);
        Assert.Contains(vm.ResolutionOptions, x => x.Value == "3072x1024");
        Assert.DoesNotContain(vm.ResolutionOptions, x => x.Value == "1792x1024");

        vm.ShowAllModels = true;
        vm.SelectedModel = vm.Models.Single(m => m.Id == "text-model");
        vm.ShowAllModels = false;

        Assert.Null(vm.SelectedModel);
        Assert.Equal("text-model", second.SelectedModel);
        Assert.True(store.SaveCount > 0);
    }

    [Fact]
    public void SelectingResolutionOption_UpdatesViewModelAndConfig()
    {
        var config = new AppConfig();
        var group = new ConnectionGroup
        {
            Id = "default",
            Name = "Default",
            BaseUrl = "https://api.openai.com"
        };
        config.Groups = [group];
        config.CurrentGroupId = group.Id;
        group.CustomResolutions.Add("2048x2048");
        var vm = new MainWindowViewModel(
            new MemoryConfigStore(config),
            new FakeImageClient([]),
            new FakeFileDialogService(),
            config,
            new HistoryStore(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))));

        var option = vm.ResolutionOptions.Single(x => x.Value == "2048x2048");
        vm.SelectedResolutionOption = option;

        Assert.Same(option, vm.SelectedResolutionOption);
        Assert.Equal("2048x2048", vm.SelectedResolution);
        Assert.Equal("2048x2048", group.SelectedResolution);
    }

    [Fact]
    public void SelectingResolutionOption_UpdatesResultAspectRatio()
    {
        var config = new AppConfig();
        var group = new ConnectionGroup
        {
            Id = "default",
            Name = "Default",
            BaseUrl = "https://api.openai.com",
            SelectedResolution = "1024x1024"
        };
        config.Groups = [group];
        config.CurrentGroupId = group.Id;
        var vm = new MainWindowViewModel(
            new MemoryConfigStore(config),
            new FakeImageClient([]),
            new FakeFileDialogService(),
            config,
            new HistoryStore(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))));

        // Verify initial aspect ratio is 1.0 (1024x1024 is square)
        Assert.Equal(1.0, vm.ResultAspectRatio, precision: 3);

        // Select a wide resolution (2048x1152 = 16:9)
        var wideOption = vm.ResolutionOptions.First(x => x.Value == "2048x1152");
        vm.SelectedResolutionOption = wideOption;

        Assert.Equal("2048x1152", vm.SelectedResolution);
        Assert.Equal(2048.0 / 1152.0, vm.ResultAspectRatio, precision: 3);

        // Select a tall resolution (1152x2048 = 9:16)
        var tallOption = vm.ResolutionOptions.First(x => x.Value == "1152x2048");
        vm.SelectedResolutionOption = tallOption;

        Assert.Equal("1152x2048", vm.SelectedResolution);
        Assert.Equal(1152.0 / 2048.0, vm.ResultAspectRatio, precision: 3);

        // Select auto: aspect ratio should reset to 1.0
        var autoOption = vm.ResolutionOptions.First(x => x.Value == "auto");
        vm.SelectedResolutionOption = autoOption;

        Assert.Equal("auto", vm.SelectedResolution);
        Assert.Equal(1.0, vm.ResultAspectRatio, precision: 3);
    }

    [Fact]
    public void SelectingResolutionOption_FiresPropertyChangedForSelectedResolution()
    {
        var config = new AppConfig();
        var group = new ConnectionGroup
        {
            Id = "default",
            Name = "Default",
            BaseUrl = "https://api.openai.com",
            SelectedResolution = "auto"
        };
        config.Groups = [group];
        config.CurrentGroupId = group.Id;
        var vm = new MainWindowViewModel(
            new MemoryConfigStore(config),
            new FakeImageClient([]),
            new FakeFileDialogService(),
            config,
            new HistoryStore(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))));

        var changedProperties = new List<string?>();
        vm.PropertyChanged += (_, e) => changedProperties.Add(e.PropertyName);

        // 2048x1152 is 16:9, aspect ratio differs from auto (1.0)
        var option = vm.ResolutionOptions.First(x => x.Value == "2048x1152");
        vm.SelectedResolutionOption = option;

        Assert.Contains("SelectedResolutionOption", changedProperties);
        Assert.Contains("SelectedResolution", changedProperties);
        Assert.Contains("ResultAspectRatio", changedProperties);
    }

    private sealed class MemoryConfigStore(AppConfig config) : IConfigStore
    {
        public int SaveCount { get; private set; }
        public Task<AppConfig> LoadAsync(CancellationToken cancellationToken = default) => Task.FromResult(config);

        public Task SaveAsync(AppConfig config, CancellationToken cancellationToken = default)
        {
            SaveCount++;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeImageClient(IReadOnlyList<AiModel> models) : IOpenAiImageClient
    {
        public Task<IReadOnlyList<AiModel>> GetModelsAsync(string baseUrl, string apiKey, CancellationToken cancellationToken = default) =>
            Task.FromResult(models);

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
