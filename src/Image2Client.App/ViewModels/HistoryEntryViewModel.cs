using Avalonia.Media.Imaging;
using Image2Client.Core.History;

namespace Image2Client.App.ViewModels;

public sealed class HistoryEntryViewModel : ObservableObject
{
    private bool _isSelected;
    private Bitmap? _thumbnail;
    private bool _thumbnailLoaded;

    public HistoryEntryViewModel(HistoryEntry entry, string historyDirectory)
    {
        Entry = entry;
        ResultImagePath = Path.Combine(historyDirectory, entry.Id, entry.ResultFileName);
        ReferenceImagePaths = entry.ReferenceFileNames
            .Select(f => Path.Combine(historyDirectory, entry.Id, f))
            .ToList();
    }

    public HistoryEntry Entry { get; }
    public string ResultImagePath { get; }
    public IReadOnlyList<string> ReferenceImagePaths { get; }

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }

    public Bitmap? Thumbnail
    {
        get
        {
            if (!_thumbnailLoaded)
            {
                _thumbnailLoaded = true;
                LoadThumbnail();
            }

            return _thumbnail;
        }
    }

    public string TimeLabel => Entry.Timestamp.ToLocalTime().ToString("MM/dd HH:mm");
    public string PromptPreview => Entry.Prompt.Length > 80 ? Entry.Prompt[..80] + "\u2026" : Entry.Prompt;
    public string ModelLabel => Entry.ModelId;
    public string ParamsLabel => $"{Entry.Resolution} \u00b7 {Entry.Quality}";
    public int ReferenceCount => Entry.ReferenceFileNames.Count;

    public void DisposeThumbnail()
    {
        _thumbnail?.Dispose();
        _thumbnail = null;
    }

    private void LoadThumbnail()
    {
        if (!File.Exists(ResultImagePath))
        {
            return;
        }

        try
        {
            using var stream = File.OpenRead(ResultImagePath);
            _thumbnail = Bitmap.DecodeToWidth(stream, 96);
            OnPropertyChanged(nameof(Thumbnail));
        }
        catch
        {
            // ignore — thumbnail stays null
        }
    }
}
