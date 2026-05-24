using Image2Client.Core.Images;

namespace Image2Client.Tests.Images;

public sealed class ReferenceImageValidatorTests
{
    [Fact]
    public void Validate_AllowsSixteenImagesForGptImageModels()
    {
        using var files = new TempImageFiles(16, ".png");

        var result = ReferenceImageValidator.Validate(files.Paths, "gpt-image-1");

        Assert.True(result.IsValid);
        Assert.Equal(16, result.Paths.Count);
    }

    [Fact]
    public void Validate_LimitsDalle2ToOneImage()
    {
        using var files = new TempImageFiles(2, ".png");

        var result = ReferenceImageValidator.Validate(files.Paths, "dall-e-2");

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Contains("at most 1", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Validate_RejectsUnsupportedExtensions()
    {
        using var files = new TempImageFiles(1, ".gif");

        var result = ReferenceImageValidator.Validate(files.Paths, "gpt-image-1");

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Contains("Unsupported", StringComparison.OrdinalIgnoreCase));
    }

    private sealed class TempImageFiles : IDisposable
    {
        private readonly string _directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

        public TempImageFiles(int count, string extension)
        {
            Directory.CreateDirectory(_directory);
            Paths = Enumerable.Range(0, count)
                .Select(i =>
                {
                    var path = Path.Combine(_directory, $"image-{i}{extension}");
                    File.WriteAllBytes(path, [0, 1, 2, 3]);
                    return path;
                })
                .ToList();
        }

        public IReadOnlyList<string> Paths { get; }

        public void Dispose()
        {
            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, recursive: true);
            }
        }
    }
}
