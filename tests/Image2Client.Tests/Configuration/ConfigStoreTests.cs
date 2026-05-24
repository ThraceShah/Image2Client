using Image2Client.Core.Configuration;
using Image2Client.Core.OpenAI;

namespace Image2Client.Tests.Configuration;

public sealed class ConfigStoreTests
{
    [Fact]
    public async Task SaveAndLoad_PreservesGroupsAndPreferences()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var store = new JsonConfigStore(new AppPaths(root));
        var config = AppConfig.CreateDefault();
        var group = config.EnsureCurrentGroup();
        group.Name = "OpenAI";
        group.BaseUrl = "https://example.com/v1/";
        group.ApiKey = "sk-test";
        group.SelectedModel = "gpt-image-1";
        group.SelectedResolution = "1024x1536";
        group.SelectedQuality = "high";
        group.UseEditMode = false;
        group.CustomResolutions.Add("2048x2048");
        group.AvailableModels.Add(new AiModel("gpt-image-1", "openai"));
        group.AvailableModels.Add(new AiModel("text-only", "compat"));
        config.CustomResolutions.Add("2048x2048");
        config.LastImageFolder = "/tmp/images";
        config.AllowMultipleInstances = true;

        await store.SaveAsync(config);

        var loaded = await store.LoadAsync();
        var loadedGroup = loaded.EnsureCurrentGroup();
        Assert.Equal("OpenAI", loadedGroup.Name);
        Assert.Equal("https://example.com/v1", loadedGroup.BaseUrl);
        Assert.Equal("sk-test", loadedGroup.ApiKey);
        Assert.Equal("gpt-image-1", loadedGroup.SelectedModel);
        Assert.Equal("1024x1536", loadedGroup.SelectedResolution);
        Assert.Equal("high", loadedGroup.SelectedQuality);
        Assert.False(loadedGroup.UseEditMode);
        Assert.Contains("2048x2048", loadedGroup.CustomResolutions);
        Assert.Contains(loadedGroup.AvailableModels, m => m.Id == "gpt-image-1");
        Assert.Contains(loadedGroup.AvailableModels, m => m.Id == "text-only");
        Assert.Contains("2048x2048", loaded.CustomResolutions);
        Assert.Equal("/tmp/images", loaded.LastImageFolder);
        Assert.True(loaded.AllowMultipleInstances);
    }

    [Theory]
    [InlineData("1024x1024", true)]
    [InlineData("2048X1536", true)]
    [InlineData("1920x1088", true)]
    [InlineData("auto", false)]
    [InlineData("1024", false)]
    [InlineData("32x1024", false)]
    [InlineData("1920x1080", false)]
    [InlineData("3840x1024", false)]
    [InlineData("99999x1024", false)]
    public void CustomResolutionValidation_IsStrict(string value, bool expected)
    {
        Assert.Equal(expected, ResolutionValidator.IsValidCustomResolution(value));
    }
}
