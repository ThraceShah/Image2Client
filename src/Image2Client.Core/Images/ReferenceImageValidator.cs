namespace Image2Client.Core.Images;

public static class ReferenceImageValidator
{
    public const int GptImageMaxCount = 16;
    public const int Dalle2MaxCount = 1;
    public const long MaxBytes = 50L * 1024 * 1024;

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png",
        ".jpg",
        ".jpeg",
        ".webp"
    };

    public static int GetMaxCountForModel(string? modelId) =>
        string.Equals(modelId, "dall-e-2", StringComparison.OrdinalIgnoreCase)
            ? Dalle2MaxCount
            : GptImageMaxCount;

    public static ReferenceImageValidationResult Validate(IEnumerable<string> paths, string? modelId)
    {
        var list = paths.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var errors = new List<string>();
        var maxCount = GetMaxCountForModel(modelId);

        if (list.Count > maxCount)
        {
            errors.Add($"The selected model allows at most {maxCount} reference image(s).");
        }

        foreach (var path in list)
        {
            if (!File.Exists(path))
            {
                errors.Add($"File not found: {path}");
                continue;
            }

            var extension = Path.GetExtension(path);
            if (!AllowedExtensions.Contains(extension))
            {
                errors.Add($"Unsupported image type: {Path.GetFileName(path)}");
            }

            var info = new FileInfo(path);
            if (info.Length > MaxBytes)
            {
                errors.Add($"Image is larger than 50MB: {Path.GetFileName(path)}");
            }
        }

        return new ReferenceImageValidationResult(list, errors);
    }
}

public sealed record ReferenceImageValidationResult(IReadOnlyList<string> Paths, IReadOnlyList<string> Errors)
{
    public bool IsValid => Errors.Count == 0;
}
