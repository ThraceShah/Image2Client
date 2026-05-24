using Avalonia.Controls;
using Avalonia.Platform.Storage;

namespace Image2Client.App.Services;

public interface IFileDialogService
{
    Task<IReadOnlyList<string>> PickReferenceImagesAsync(Window owner, string? startFolder, CancellationToken cancellationToken = default);
    Task<string?> SaveImageAsync(Window owner, byte[] bytes, string defaultExtension, CancellationToken cancellationToken = default);
}

public sealed class FileDialogService : IFileDialogService
{
    public async Task<IReadOnlyList<string>> PickReferenceImagesAsync(Window owner, string? startFolder, CancellationToken cancellationToken = default)
    {
        var provider = owner.StorageProvider;
        IStorageFolder? folder = null;
        var previousDirectory = Environment.CurrentDirectory;
        if (!string.IsNullOrWhiteSpace(startFolder) && Directory.Exists(startFolder))
        {
            folder = await provider.TryGetFolderFromPathAsync(startFolder);
            Environment.CurrentDirectory = startFolder;
        }

        try
        {
            var files = await provider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Select reference images",
                AllowMultiple = true,
                SuggestedStartLocation = folder,
                FileTypeFilter =
                [
                    new FilePickerFileType("Images")
                    {
                        Patterns = ["*.png", "*.jpg", "*.jpeg", "*.webp"],
                        MimeTypes = ["image/png", "image/jpeg", "image/webp"]
                    }
                ]
            });

            return files.Select(f => f.Path.LocalPath).ToList();
        }
        finally
        {
            Environment.CurrentDirectory = previousDirectory;
        }
    }

    public async Task<string?> SaveImageAsync(Window owner, byte[] bytes, string defaultExtension, CancellationToken cancellationToken = default)
    {
        var file = await owner.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Save generated image",
            SuggestedFileName = $"image2client-{DateTime.Now:yyyyMMdd-HHmmss}{defaultExtension}",
            FileTypeChoices =
            [
                new FilePickerFileType("Image")
                {
                    Patterns = ["*.png", "*.jpg", "*.jpeg", "*.webp"],
                    MimeTypes = ["image/png", "image/jpeg", "image/webp"]
                }
            ]
        });

        if (file is null)
        {
            return null;
        }

        await using var stream = await file.OpenWriteAsync();
        await stream.WriteAsync(bytes, cancellationToken);
        return file.Path.LocalPath;
    }
}
