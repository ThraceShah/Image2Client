using Image2Client.Core.Configuration;
using Image2Client.Core.OpenAI;
using Avalonia.Media.Imaging;

namespace Image2Client.App.ViewModels;

public sealed class ConnectionGroupViewModel : ObservableObject
{
    private readonly ConnectionGroup _group;

    public ConnectionGroupViewModel(ConnectionGroup group)
    {
        _group = group;
    }

    public ConnectionGroup Model => _group;
    public string Id => _group.Id;

    public string Name
    {
        get => _group.Name;
        set
        {
            if (_group.Name != value)
            {
                _group.Name = value;
                OnPropertyChanged();
            }
        }
    }

    public string BaseUrl
    {
        get => _group.BaseUrl;
        set
        {
            var normalized = UrlUtilities.NormalizeBaseUrl(value);
            if (_group.BaseUrl != normalized)
            {
                _group.BaseUrl = normalized;
                OnPropertyChanged();
            }
        }
    }

    public string? SelectedModel
    {
        get => _group.SelectedModel;
        set
        {
            if (_group.SelectedModel != value)
            {
                _group.SelectedModel = value;
                OnPropertyChanged();
            }
        }
    }

    public string SelectedResolution
    {
        get => _group.SelectedResolution;
        set
        {
            if (_group.SelectedResolution != value)
            {
                _group.SelectedResolution = value;
                OnPropertyChanged();
            }
        }
    }

    public string SelectedQuality
    {
        get => _group.SelectedQuality;
        set
        {
            var normalized = QualityOptions.Normalize(value);
            if (_group.SelectedQuality != normalized)
            {
                _group.SelectedQuality = normalized;
                OnPropertyChanged();
            }
        }
    }

    public bool UseEditMode
    {
        get => _group.UseEditMode;
        set
        {
            if (_group.UseEditMode != value)
            {
                _group.UseEditMode = value;
                OnPropertyChanged();
            }
        }
    }

    public override string ToString() => Name;
}

public sealed class ModelOption(AiModel model)
{
    public AiModel Model { get; } = model;
    public string Id => Model.Id;
    public override string ToString() => Id;
}

public sealed class ReferenceImageItem : IDisposable
{
    public ReferenceImageItem(string path)
    {
        Path = path;
        try
        {
            using var stream = File.OpenRead(path);
            Thumbnail = Bitmap.DecodeToWidth(stream, 96);
        }
        catch
        {
            Thumbnail = null;
        }
    }

    public string Path { get; }
    public string FileName => System.IO.Path.GetFileName(Path);
    public Bitmap? Thumbnail { get; }
    public override string ToString() => FileName;

    public void Dispose() => Thumbnail?.Dispose();
}

public sealed class QualityOption(string value, string label)
{
    public string Value { get; } = value;
    public string Label { get; } = label;
    public override string ToString() => Label;
}

public sealed class ResolutionOption(string value, string label, string group, bool isHeader = false)
{
    public string Value { get; } = value;
    public string Label { get; } = label;
    public string Group { get; } = group;
    public bool IsHeader { get; } = isHeader;
    public override string ToString() => IsHeader ? Group : Label;
}
