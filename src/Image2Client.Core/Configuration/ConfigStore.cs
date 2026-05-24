using System.Text.Json;
using Image2Client.Core.Json;

namespace Image2Client.Core.Configuration;

public interface IConfigStore
{
    Task<AppConfig> LoadAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(AppConfig config, CancellationToken cancellationToken = default);
}

public sealed class JsonConfigStore : IConfigStore
{
    private readonly AppPaths _paths;

    public JsonConfigStore(AppPaths paths)
    {
        _paths = paths;
    }

    public async Task<AppConfig> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_paths.ConfigFile))
        {
            return AppConfig.CreateDefault();
        }

        await using var stream = File.OpenRead(_paths.ConfigFile);
        var config = await JsonSerializer.DeserializeAsync(stream, AppJsonContext.Default.AppConfig, cancellationToken);
        return Normalize(config ?? AppConfig.CreateDefault());
    }

    public async Task SaveAsync(AppConfig config, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(_paths.ConfigDirectory);
        Normalize(config);

        var tempFile = $"{_paths.ConfigFile}.{Guid.NewGuid():N}.tmp";
        await using (var stream = File.Create(tempFile))
        {
            await JsonSerializer.SerializeAsync(stream, config, AppJsonContext.Default.AppConfig, cancellationToken);
        }

        try
        {
            if (File.Exists(_paths.ConfigFile))
            {
                File.Move(tempFile, _paths.ConfigFile, overwrite: true);
            }
            else
            {
                File.Move(tempFile, _paths.ConfigFile);
            }
        }
        finally
        {
            if (File.Exists(tempFile))
            {
                File.Delete(tempFile);
            }
        }
    }

    private static AppConfig Normalize(AppConfig config)
    {
        config.CustomResolutions = config.CustomResolutions
            .Where(ResolutionValidator.IsValidCustomResolution)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToList();

        foreach (var group in config.Groups)
        {
            if (group.CustomResolutions.Count == 0 && config.CustomResolutions.Count > 0)
            {
                group.CustomResolutions.AddRange(config.CustomResolutions);
            }

            group.CustomResolutions = group.CustomResolutions
                .Where(ResolutionValidator.IsValidCustomResolution)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Order(StringComparer.OrdinalIgnoreCase)
                .ToList();

            group.AvailableModels = group.AvailableModels
                .Where(m => !string.IsNullOrWhiteSpace(m.Id))
                .DistinctBy(m => m.Id, StringComparer.OrdinalIgnoreCase)
                .OrderBy(m => m.Id, StringComparer.OrdinalIgnoreCase)
                .ToList();

            group.SelectedResolution = string.IsNullOrWhiteSpace(group.SelectedResolution)
                ? AppConfig.DefaultResolution
                : group.SelectedResolution;
            group.SelectedQuality = QualityOptions.Normalize(group.SelectedQuality);
            group.BaseUrl = UrlUtilities.NormalizeBaseUrl(group.BaseUrl);
            group.ApiKey ??= "";
        }

        config.EnsureCurrentGroup();
        return config;
    }
}

public static class QualityOptions
{
    public static readonly IReadOnlyList<string> Values = ["auto", "low", "medium", "high"];

    public static string Normalize(string? value) =>
        Values.Contains(value ?? "", StringComparer.OrdinalIgnoreCase)
            ? value!.ToLowerInvariant()
            : "auto";
}

public static class ResolutionValidator
{
    public static bool IsValidOption(string value) =>
        value == "auto" || IsValidCustomResolution(value);

    public static bool IsValidCustomResolution(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var parts = value.Split('x', 'X');
        if (parts.Length != 2)
        {
            return false;
        }

        if (!int.TryParse(parts[0], out var width)
            || !int.TryParse(parts[1], out var height)
            || width < 64
            || height < 64
            || width > 3840
            || height > 3840
            || width % 16 != 0
            || height % 16 != 0)
        {
            return false;
        }

        var ratio = Math.Max(width, height) / (double)Math.Min(width, height);
        var pixels = width * height;
        return ratio <= 3.0
               && pixels >= 655_360
               && pixels <= 8_294_400;
    }
}

public static class UrlUtilities
{
    public static string NormalizeBaseUrl(string? baseUrl)
    {
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            return "https://api.openai.com";
        }

        return baseUrl.Trim().TrimEnd('/');
    }
}
