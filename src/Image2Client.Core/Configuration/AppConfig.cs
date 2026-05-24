using System.Text.Json.Serialization;
using Image2Client.Core.OpenAI;

namespace Image2Client.Core.Configuration;

public sealed class AppConfig
{
    public const string DefaultResolution = "auto";
    public const string DefaultQuality = "auto";
    public const int DefaultMaxReferenceImages = 16;
    public static readonly IReadOnlyList<string> DefaultResolutionOptions =
    [
        "auto",
        "1024x1024",
        "2048x2048",
        "1024x768",
        "2048x1536",
        "768x1024",
        "1536x2048",
        "1280x1024",
        "2560x2048",
        "1024x1280",
        "2048x2560",
        "1024x1536",
        "1536x1024",
        "1360x2048",
        "2048x1360",
        "864x1536",
        "1152x2048",
        "2160x3840",
        "1536x864",
        "2048x1152",
        "3840x2160",
        "1024x2048",
        "1344x2688",
        "1920x3840",
        "2048x1024",
        "2688x1344",
        "3840x1920",
        "864x2016",
        "1152x2688",
        "1648x3840",
        "2016x864",
        "2688x1152",
        "3840x1648"
    ];

    public string? CurrentGroupId { get; set; }
    public List<ConnectionGroup> Groups { get; set; } = [];
    public List<string> CustomResolutions { get; set; } = [];
    public string? LastImageFolder { get; set; }
    public bool MinimizeToTrayOnClose { get; set; } = true;
    public bool AllowMultipleInstances { get; set; }

    [JsonIgnore]
    public IReadOnlyList<string> ResolutionOptions =>
        [.. DefaultResolutionOptions, .. CustomResolutions.Where(x => !DefaultResolutionOptions.Contains(x, StringComparer.OrdinalIgnoreCase))];

    public static AppConfig CreateDefault()
    {
        var group = new ConnectionGroup
        {
            Id = Guid.NewGuid().ToString("N"),
            Name = "Default",
            BaseUrl = "https://api.openai.com",
            ApiKey = "",
            SelectedResolution = DefaultResolution,
            SelectedQuality = DefaultQuality,
            UseEditMode = true
        };

        return new AppConfig
        {
            CurrentGroupId = group.Id,
            Groups = [group]
        };
    }

    public ConnectionGroup EnsureCurrentGroup()
    {
        if (Groups.Count == 0)
        {
            var defaultConfig = CreateDefault();
            Groups = defaultConfig.Groups;
            CurrentGroupId = defaultConfig.CurrentGroupId;
        }

        var group = Groups.FirstOrDefault(g => g.Id == CurrentGroupId) ?? Groups[0];
        CurrentGroupId = group.Id;
        return group;
    }
}

public sealed class ConnectionGroup
{
    public required string Id { get; set; }
    public required string Name { get; set; }
    public required string BaseUrl { get; set; }
    public string? ApiKey { get; set; }
    public string? SelectedModel { get; set; }
    public string SelectedResolution { get; set; } = AppConfig.DefaultResolution;
    public string SelectedQuality { get; set; } = AppConfig.DefaultQuality;
    public bool UseEditMode { get; set; } = true;
    public List<string> CustomResolutions { get; set; } = [];
    public List<AiModel> AvailableModels { get; set; } = [];

    [JsonIgnore]
    public IReadOnlyList<string> ResolutionOptions =>
        [.. AppConfig.DefaultResolutionOptions, .. CustomResolutions.Where(x => !AppConfig.DefaultResolutionOptions.Contains(x, StringComparer.OrdinalIgnoreCase))];
}
