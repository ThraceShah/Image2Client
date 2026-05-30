using System.Collections.ObjectModel;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Image2Client.App.Services;
using Image2Client.Core.Configuration;
using Image2Client.Core.History;
using Image2Client.Core.Images;
using Image2Client.Core.OpenAI;

namespace Image2Client.App.ViewModels;

public sealed class MainWindowViewModel : ObservableObject
{
    private readonly IConfigStore _configStore;
    private readonly IOpenAiImageClient _imageClient;
    private readonly IFileDialogService _fileDialogService;
    private readonly AppConfig _config;
    private readonly HistoryStore _historyStore;
    private readonly List<AiModel> _allModels = [];
    private CancellationTokenSource? _generationCts;
    private Window? _owner;
    private ConnectionGroupViewModel? _selectedGroup;
    private ModelOption? _selectedModel;
    private ResolutionOption? _selectedResolutionOption;
    private string _apiKey = "";
    private bool _showAllModels;
    private string _prompt = "";
    private string _customResolution = "";
    private string _status = "Ready.";
    private bool _isBusy;
    private bool _isHistoryOpen;
    private byte[]? _generatedBytes;
    private Bitmap? _generatedPreview;
    private double _resultAspectRatio = 1.0;

    public MainWindowViewModel(
        IConfigStore configStore,
        IOpenAiImageClient imageClient,
        IFileDialogService fileDialogService,
        AppConfig config,
        HistoryStore historyStore)
    {
        _configStore = configStore;
        _imageClient = imageClient;
        _fileDialogService = fileDialogService;
        _config = config;
        _historyStore = historyStore;

        Groups = new ObservableCollection<ConnectionGroupViewModel>(
            _config.Groups.Select(g => new ConnectionGroupViewModel(g)));
        ResolutionOptions = new ObservableCollection<ResolutionOption>();
        QualityOptions =
        [
            new("auto", "Auto"),
            new("low", "Low"),
            new("medium", "Medium"),
            new("high", "High")
        ];

        AddGroupCommand = new RelayCommand(_ => AddGroup());
        DeleteGroupCommand = new RelayCommand(_ => DeleteSelectedGroup(), _ => Groups.Count > 1);
        SaveSettingsCommand = new AsyncCommand(SaveSettingsAsync);
        RefreshModelsCommand = new AsyncCommand(RefreshModelsAsync, () => SelectedGroup is not null && !string.IsNullOrWhiteSpace(ApiKey));
        AddCustomResolutionCommand = new RelayCommand(_ => AddCustomResolution());
        AddReferenceImagesCommand = new AsyncCommand(AddReferenceImagesAsync);
        RemoveReferenceImageCommand = new RelayCommand(RemoveReferenceImage);
        GenerateCommand = new AsyncCommand(GenerateAsync, CanGenerate);
        CancelCommand = new RelayCommand(_ => CancelGeneration(), _ => IsBusy);
        SaveImageCommand = new AsyncCommand(SaveImageAsync, () => GeneratedBytes is not null);
        ToggleHistoryCommand = new RelayCommand(_ => IsHistoryOpen = !IsHistoryOpen);
        DeleteHistoryEntryCommand = new RelayCommand(obj => _ = DeleteHistoryEntryAsync(obj as HistoryEntryViewModel));
        DeleteSelectedHistoryEntriesCommand = new AsyncCommand(DeleteSelectedHistoryEntriesAsync, () => HasSelectedHistoryEntries);
        ClearHistoryCommand = new AsyncCommand(ClearHistoryAsync);
        RegenerateFromHistoryCommand = new RelayCommand(
            obj => _ = RegenerateFromHistoryAsync(obj as HistoryEntryViewModel),
            _ => !IsBusy);

        SelectedGroup = Groups.FirstOrDefault(g => g.Id == _config.CurrentGroupId) ?? Groups.First();
        SelectedQualityOption = QualityOptions.First(q => q.Value == SelectedGroup.SelectedQuality);

        HistoryEntries = [];
        _ = LoadHistoryAsync();
    }

    public ObservableCollection<ConnectionGroupViewModel> Groups { get; }
    public ObservableCollection<ModelOption> Models { get; } = [];
    public ObservableCollection<ResolutionOption> ResolutionOptions { get; }
    public ObservableCollection<QualityOption> QualityOptions { get; }
    public ObservableCollection<ReferenceImageItem> ReferenceImages { get; } = [];

    public RelayCommand AddGroupCommand { get; }
    public RelayCommand DeleteGroupCommand { get; }
    public AsyncCommand SaveSettingsCommand { get; }
    public AsyncCommand RefreshModelsCommand { get; }
    public RelayCommand AddCustomResolutionCommand { get; }
    public AsyncCommand AddReferenceImagesCommand { get; }
    public RelayCommand RemoveReferenceImageCommand { get; }
    public AsyncCommand GenerateCommand { get; }
    public RelayCommand CancelCommand { get; }
    public AsyncCommand SaveImageCommand { get; }
    public RelayCommand ToggleHistoryCommand { get; }
    public RelayCommand DeleteHistoryEntryCommand { get; }
    public AsyncCommand DeleteSelectedHistoryEntriesCommand { get; }
    public AsyncCommand ClearHistoryCommand { get; }
    public RelayCommand RegenerateFromHistoryCommand { get; }

    public ObservableCollection<HistoryEntryViewModel> HistoryEntries { get; }

    public bool IsHistoryOpen
    {
        get => _isHistoryOpen;
        set => SetProperty(ref _isHistoryOpen, value);
    }

    public bool HasSelectedHistoryEntries => HistoryEntries.Any(e => e.IsSelected);

    public bool MinimizeToTrayOnClose
    {
        get => _config.MinimizeToTrayOnClose;
        set
        {
            if (_config.MinimizeToTrayOnClose != value)
            {
                _config.MinimizeToTrayOnClose = value;
                OnPropertyChanged();
                _ = SaveQuietlyAsync();
            }
        }
    }

    public bool AllowMultipleInstances
    {
        get => _config.AllowMultipleInstances;
        set
        {
            if (_config.AllowMultipleInstances != value)
            {
                _config.AllowMultipleInstances = value;
                OnPropertyChanged();
                _ = SaveQuietlyAsync();
            }
        }
    }

    public ConnectionGroupViewModel? SelectedGroup
    {
        get => _selectedGroup;
        set
        {
            if (SetProperty(ref _selectedGroup, value) && value is not null)
            {
                _config.CurrentGroupId = value.Id;
                LoadGroupModels(value.Model);
                LoadGroupResolutionOptions(value.Model);
                SetSelectedResolution(value.SelectedResolution, save: false);
                SelectedQualityOption = QualityOptions.FirstOrDefault(q => q.Value == value.SelectedQuality) ?? QualityOptions[0];
                UseEditMode = value.UseEditMode;
                SelectedModel = Models.FirstOrDefault(m => m.Id == value.SelectedModel);
                ApiKey = value.Model.ApiKey ?? "";
                Status = string.IsNullOrWhiteSpace(ApiKey)
                    ? "Enter an API key for this group."
                    : "API key loaded from config.";
                _ = SaveQuietlyAsync();
            }
        }
    }

    public string GroupName
    {
        get => SelectedGroup?.Name ?? "";
        set
        {
            if (SelectedGroup is null) return;
            SelectedGroup.Name = string.IsNullOrWhiteSpace(value) ? "Untitled" : value.Trim();
            OnPropertyChanged();
            _ = SaveQuietlyAsync();
        }
    }

    public string BaseUrl
    {
        get => SelectedGroup?.BaseUrl ?? "";
        set
        {
            if (SelectedGroup is null) return;
            SelectedGroup.BaseUrl = value;
            OnPropertyChanged();
            _ = SaveQuietlyAsync();
        }
    }

    public string ApiKey
    {
        get => _apiKey;
        set
        {
            if (SetProperty(ref _apiKey, value))
            {
                RefreshModelsCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public bool ShowAllModels
    {
        get => _showAllModels;
        set
        {
            if (SetProperty(ref _showAllModels, value))
            {
                RebuildModelList();
            }
        }
    }

    public ModelOption? SelectedModel
    {
        get => _selectedModel;
        set
        {
            if (SetProperty(ref _selectedModel, value) && SelectedGroup is not null)
            {
                SelectedGroup.SelectedModel = value?.Id;
                TrimReferenceImagesForModel();
                GenerateCommand.RaiseCanExecuteChanged();
                _ = SaveQuietlyAsync();
            }
        }
    }

    public string SelectedResolution
    {
        get => SelectedGroup?.SelectedResolution ?? AppConfig.DefaultResolution;
        set => SetSelectedResolution(value);
    }

    public ResolutionOption? SelectedResolutionOption
    {
        get => _selectedResolutionOption;
        set
        {
            if (value is null)
            {
                SetProperty(ref _selectedResolutionOption, null);
                return;
            }

            if (value.IsHeader)
            {
                OnPropertyChanged(nameof(SelectedResolutionOption));
                return;
            }

            if (SetProperty(ref _selectedResolutionOption, value))
            {
                SetSelectedResolution(value.Value, updateSelectedOption: false);
            }
        }
    }

    private void SetSelectedResolution(string value, bool save = true, bool updateSelectedOption = true)
    {
        if (SelectedGroup is null)
        {
            return;
        }

        if (!ResolutionValidator.IsValidOption(value))
        {
            value = AppConfig.DefaultResolution;
        }

        if (SelectedGroup.SelectedResolution != value)
        {
            SelectedGroup.SelectedResolution = value;
        }

        ResultAspectRatio = ParseAspectRatio(value);
        OnPropertyChanged(nameof(SelectedResolution));

        if (updateSelectedOption)
        {
            SyncSelectedResolutionOption();
        }

        if (save)
        {
            _ = SaveQuietlyAsync();
        }
    }

    private void SyncSelectedResolutionOption()
    {
        var option = ResolutionOptions.FirstOrDefault(x =>
            !x.IsHeader && x.Value.Equals(SelectedResolution, StringComparison.OrdinalIgnoreCase));
        SetProperty(ref _selectedResolutionOption, option, nameof(SelectedResolutionOption));
    }

    public QualityOption? SelectedQualityOption
    {
        get => QualityOptions.FirstOrDefault(q => q.Value == (SelectedGroup?.SelectedQuality ?? "auto"));
        set
        {
            if (SelectedGroup is null || value is null) return;
            SelectedGroup.SelectedQuality = value.Value;
            OnPropertyChanged();
            _ = SaveQuietlyAsync();
        }
    }

    public bool UseEditMode
    {
        get => SelectedGroup?.UseEditMode ?? true;
        set
        {
            if (SelectedGroup is null) return;
            SelectedGroup.UseEditMode = value;
            OnPropertyChanged();
            _ = SaveQuietlyAsync();
        }
    }

    public string CustomResolution
    {
        get => _customResolution;
        set => SetProperty(ref _customResolution, value);
    }

    public string Prompt
    {
        get => _prompt;
        set
        {
            if (SetProperty(ref _prompt, value))
            {
                GenerateCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        set
        {
            if (SetProperty(ref _isBusy, value))
            {
                CancelCommand.RaiseCanExecuteChanged();
                GenerateCommand.RaiseCanExecuteChanged();
                RegenerateFromHistoryCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public byte[]? GeneratedBytes
    {
        get => _generatedBytes;
        private set
        {
            if (SetProperty(ref _generatedBytes, value))
            {
                SaveImageCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public Bitmap? GeneratedPreview
    {
        get => _generatedPreview;
        private set => SetProperty(ref _generatedPreview, value);
    }

    public double ResultAspectRatio
    {
        get => _resultAspectRatio;
        private set => SetProperty(ref _resultAspectRatio, value);
    }

    public void AttachOwner(Window owner) => _owner = owner;

    public async Task AddReferenceImagePathsForTestingAsync(IReadOnlyList<string> paths, CancellationToken cancellationToken = default)
    {
        await AddReferenceImagePathsAsync(paths, cancellationToken);
    }

    public async Task RefreshModelsForTestingAsync(CancellationToken cancellationToken = default)
    {
        await RefreshModelsAsync(cancellationToken);
    }

    public void RemoveReferenceImage(ReferenceImageItem item)
    {
        if (ReferenceImages.Remove(item))
        {
            item.Dispose();
            Status = $"Removed {item.FileName}.";
        }
    }

    private async Task SaveSettingsAsync(CancellationToken cancellationToken)
    {
        if (SelectedGroup is not null)
        {
            SelectedGroup.Model.ApiKey = ApiKey;
        }

        await _configStore.SaveAsync(_config, cancellationToken);
        Status = "Settings saved.";
    }

    private async Task RefreshModelsAsync(CancellationToken cancellationToken)
    {
        if (SelectedGroup is null)
        {
            return;
        }

        await SaveSettingsAsync(cancellationToken);
        IsBusy = true;
        Status = "Refreshing models...";
        try
        {
            _allModels.Clear();
            _allModels.AddRange(await _imageClient.GetModelsAsync(SelectedGroup.BaseUrl, ApiKey, cancellationToken));
            SelectedGroup.Model.AvailableModels = _allModels.ToList();
            RebuildModelList(SelectedGroup.SelectedModel);
            Status = $"Loaded {_allModels.Count} model(s).";
            await SaveQuietlyAsync();
        }
        catch (Exception ex)
        {
            Status = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task AddReferenceImagesAsync(CancellationToken cancellationToken)
    {
        try
        {
            if (_owner is null)
            {
                Status = "Window is not ready yet.";
                return;
            }

            var picked = await _fileDialogService.PickReferenceImagesAsync(_owner, _config.LastImageFolder, cancellationToken);
            if (picked.Count == 0)
            {
                Status = "No reference image selected.";
                return;
            }

            await AddReferenceImagePathsAsync(picked, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            Status = "Reference image selection cancelled.";
        }
        catch (Exception ex)
        {
            Status = $"Unable to add reference image: {ex.Message}";
        }
    }

    private async Task AddReferenceImagePathsAsync(IReadOnlyList<string> picked, CancellationToken cancellationToken)
    {
        if (picked.Count == 0)
        {
            return;
        }

        _config.LastImageFolder = Path.GetDirectoryName(picked[0]);
        var merged = ReferenceImages.Select(i => i.Path).Concat(picked);
        var validation = ReferenceImageValidator.Validate(merged, SelectedModel?.Id);
        ClearReferenceImages();
        foreach (var path in validation.Paths.Take(ReferenceImageValidator.GetMaxCountForModel(SelectedModel?.Id)))
        {
            ReferenceImages.Add(new ReferenceImageItem(path));
        }

        Status = validation.IsValid ? $"Selected {ReferenceImages.Count} reference image(s)." : string.Join(" ", validation.Errors);
        await SaveQuietlyAsync();
    }

    private async Task GenerateAsync(CancellationToken cancellationToken)
    {
        if (SelectedGroup is null || SelectedModel is null)
        {
            return;
        }

        var validation = ReferenceImageValidator.Validate(ReferenceImages.Select(i => i.Path), SelectedModel.Id);
        if (!validation.IsValid)
        {
            Status = string.Join(" ", validation.Errors);
            return;
        }

        if (UseEditMode
            && validation.Paths.Count > 0
            && SelectedModel.Id.StartsWith("gpt-image-2", StringComparison.OrdinalIgnoreCase)
            && !await ConfirmGptImage2EditFallbackAsync())
        {
            return;
        }

        _generationCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        IsBusy = true;
        Status = "Generating image. Please wait and avoid changing inputs.";
        try
        {
            await SaveSettingsAsync(_generationCts.Token);
            var request = new ImageGenerationRequest(
                SelectedGroup.BaseUrl,
                ApiKey,
                SelectedModel.Id,
                Prompt.Trim(),
                SelectedResolution,
                SelectedGroup.SelectedQuality,
                UseEditMode,
                validation.Paths);

            var generated = await _imageClient.GenerateAsync(request, _generationCts.Token);
            GeneratedBytes = generated.Bytes;
            await using var stream = new MemoryStream(generated.Bytes);
            GeneratedPreview = new Bitmap(stream);
            ResultAspectRatio = GeneratedPreview.Size.Width / Math.Max(1, GeneratedPreview.Size.Height);
            await SaveHistoryEntryAsync(generated.Bytes, generated.MimeType, validation.Paths, _generationCts.Token);
            Status = "Image generated.";
        }
        catch (OperationCanceledException)
        {
            Status = "Generation cancelled.";
        }
        catch (Exception ex)
        {
            Status = ex.Message;
        }
        finally
        {
            IsBusy = false;
            _generationCts?.Dispose();
            _generationCts = null;
        }
    }

    private async Task SaveImageAsync(CancellationToken cancellationToken)
    {
        if (_owner is null || GeneratedBytes is null)
        {
            return;
        }

        var path = await _fileDialogService.SaveImageAsync(_owner, GeneratedBytes, ".png", cancellationToken);
        if (path is not null)
        {
            Status = $"Saved to {path}.";
        }
    }

    private void AddGroup()
    {
        var group = new ConnectionGroup
        {
            Id = Guid.NewGuid().ToString("N"),
            Name = $"Group {Groups.Count + 1}",
            BaseUrl = "https://api.openai.com"
        };
        _config.Groups.Add(group);
        var vm = new ConnectionGroupViewModel(group);
        Groups.Add(vm);
        SelectedGroup = vm;
        DeleteGroupCommand.RaiseCanExecuteChanged();
    }

    private void DeleteSelectedGroup()
    {
        if (SelectedGroup is null || Groups.Count <= 1)
        {
            return;
        }

        var group = SelectedGroup;
        _config.Groups.Remove(group.Model);
        Groups.Remove(group);
        SelectedGroup = Groups.First();
        DeleteGroupCommand.RaiseCanExecuteChanged();
        _ = SaveQuietlyAsync();
    }

    private void AddCustomResolution()
    {
        var value = CustomResolution.Trim().ToLowerInvariant();
        if (!ResolutionValidator.IsValidCustomResolution(value))
        {
            Status = "Custom resolution must be WxH, 16px aligned, 0.65MP-8.3MP, max side 3840, max ratio 3:1.";
            return;
        }

        if (SelectedGroup is null)
        {
            return;
        }

        if (!ResolutionOptions.Any(x => !x.IsHeader && x.Value.Equals(value, StringComparison.OrdinalIgnoreCase)))
        {
            SelectedGroup.Model.CustomResolutions.Add(value);
            LoadGroupResolutionOptions(SelectedGroup.Model);
        }

        SelectedResolution = value;
        CustomResolution = "";
        Status = $"Added resolution {value}.";
        _ = SaveQuietlyAsync();
    }

    private void RemoveReferenceImage(object? parameter)
    {
        if (parameter is ReferenceImageItem item)
        {
            RemoveReferenceImage(item);
        }
    }

    private void CancelGeneration() => _generationCts?.Cancel();

    private bool CanGenerate() =>
        !IsBusy
        && SelectedGroup is not null
        && SelectedModel is not null
        && !string.IsNullOrWhiteSpace(ApiKey)
        && !string.IsNullOrWhiteSpace(Prompt);

    private void RebuildModelList(string? preferredModelId = null)
    {
        var selectedId = preferredModelId ?? SelectedGroup?.SelectedModel ?? SelectedModel?.Id;
        Models.Clear();
        foreach (var model in _allModels.Where(m => ShowAllModels || m.Id.StartsWith("gpt-image", StringComparison.OrdinalIgnoreCase)))
        {
            Models.Add(new ModelOption(model));
        }

        var next = Models.FirstOrDefault(m => m.Id == selectedId);
        if (next is not null)
        {
            SelectedModel = next;
            return;
        }

        var selectedModelIsHidden = !string.IsNullOrWhiteSpace(selectedId)
                                    && _allModels.Any(m => m.Id.Equals(selectedId, StringComparison.OrdinalIgnoreCase));
        if (!selectedModelIsHidden)
        {
            next = Models.FirstOrDefault();
            if (next is not null)
            {
                SelectedModel = next;
                return;
            }
        }

        if (SetProperty(ref _selectedModel, null, nameof(SelectedModel)))
        {
            TrimReferenceImagesForModel();
            GenerateCommand.RaiseCanExecuteChanged();
        }
    }

    private void LoadGroupModels(ConnectionGroup group)
    {
        _allModels.Clear();
        _allModels.AddRange(group.AvailableModels);
        RebuildModelList(group.SelectedModel);
    }

    private void LoadGroupResolutionOptions(ConnectionGroup group)
    {
        ResolutionOptions.Clear();
        foreach (var option in BuildGroupedResolutionOptions(group.ResolutionOptions))
        {
            ResolutionOptions.Add(option);
        }
        SyncSelectedResolutionOption();
    }

    private void TrimReferenceImagesForModel()
    {
        var max = ReferenceImageValidator.GetMaxCountForModel(SelectedModel?.Id);
        while (ReferenceImages.Count > max)
        {
            var item = ReferenceImages[^1];
            ReferenceImages.RemoveAt(ReferenceImages.Count - 1);
            item.Dispose();
        }
    }

    private void ClearReferenceImages()
    {
        foreach (var item in ReferenceImages)
        {
            item.Dispose();
        }

        ReferenceImages.Clear();
    }

    private async Task LoadHistoryAsync()
    {
        try
        {
            var entries = await _historyStore.LoadAsync();
            foreach (var entry in entries)
            {
                AddHistoryEntryToCollection(entry);
            }
        }
        catch (Exception ex)
        {
            Status = $"Failed to load history: {ex.Message}";
        }
    }

    private void AddHistoryEntryToCollection(HistoryEntry entry)
    {
        var vm = new HistoryEntryViewModel(entry, _historyStore.HistoryDirectory);
        vm.PropertyChanged += OnHistoryEntryPropertyChanged;
        HistoryEntries.Add(vm);
    }

    private void OnHistoryEntryPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(HistoryEntryViewModel.IsSelected))
        {
            OnPropertyChanged(nameof(HasSelectedHistoryEntries));
            DeleteSelectedHistoryEntriesCommand.RaiseCanExecuteChanged();
        }
    }

    private async Task SaveHistoryEntryAsync(
        byte[] resultBytes,
        string mimeType,
        IReadOnlyList<string> refPaths,
        CancellationToken cancellationToken)
    {
        try
        {
            var entry = await _historyStore.SaveEntryAsync(
                Prompt.Trim(),
                SelectedModel!.Id,
                SelectedResolution,
                SelectedGroup!.SelectedQuality,
                UseEditMode,
                SelectedGroup.Name,
                SelectedGroup.BaseUrl,
                resultBytes,
                mimeType,
                refPaths,
                cancellationToken);

            var entryVm = new HistoryEntryViewModel(entry, _historyStore.HistoryDirectory);
            entryVm.PropertyChanged += OnHistoryEntryPropertyChanged;
            HistoryEntries.Insert(0, entryVm);
        }
        catch (Exception ex)
        {
            Status = $"History save failed: {ex.Message}";
        }
    }

    private async Task DeleteHistoryEntryAsync(HistoryEntryViewModel? entry)
    {
        if (entry is null) return;
        try
        {
            await _historyStore.DeleteEntryAsync(entry.Entry.Id);
            entry.PropertyChanged -= OnHistoryEntryPropertyChanged;
            HistoryEntries.Remove(entry);
            entry.DisposeThumbnail();
            OnPropertyChanged(nameof(HasSelectedHistoryEntries));
            DeleteSelectedHistoryEntriesCommand.RaiseCanExecuteChanged();
        }
        catch (Exception ex)
        {
            Status = $"Failed to delete history entry: {ex.Message}";
        }
    }

    private async Task DeleteSelectedHistoryEntriesAsync(CancellationToken cancellationToken)
    {
        var selected = HistoryEntries.Where(e => e.IsSelected).ToList();
        if (selected.Count == 0) return;
        try
        {
            await _historyStore.DeleteEntriesAsync(selected.Select(e => e.Entry.Id), cancellationToken);
            foreach (var entry in selected)
            {
                entry.PropertyChanged -= OnHistoryEntryPropertyChanged;
                HistoryEntries.Remove(entry);
                entry.DisposeThumbnail();
            }

            OnPropertyChanged(nameof(HasSelectedHistoryEntries));
            DeleteSelectedHistoryEntriesCommand.RaiseCanExecuteChanged();
        }
        catch (Exception ex)
        {
            Status = $"Failed to delete selected history: {ex.Message}";
        }
    }

    private async Task ClearHistoryAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _historyStore.ClearAllAsync(cancellationToken);
            foreach (var entry in HistoryEntries)
            {
                entry.PropertyChanged -= OnHistoryEntryPropertyChanged;
                entry.DisposeThumbnail();
            }

            HistoryEntries.Clear();
            OnPropertyChanged(nameof(HasSelectedHistoryEntries));
            DeleteSelectedHistoryEntriesCommand.RaiseCanExecuteChanged();
        }
        catch (Exception ex)
        {
            Status = $"Failed to clear history: {ex.Message}";
        }
    }

    private async Task RegenerateFromHistoryAsync(HistoryEntryViewModel? entry)
    {
        if (entry is null) return;

        Prompt = entry.Entry.Prompt;
        UseEditMode = entry.Entry.UseEditMode;
        SelectedResolution = entry.Entry.Resolution;
        SelectedQualityOption = QualityOptions.FirstOrDefault(q => q.Value == entry.Entry.Quality) ?? QualityOptions[0];

        var modelMatch = Models.FirstOrDefault(m => m.Id == entry.Entry.ModelId);
        if (modelMatch is not null)
        {
            SelectedModel = modelMatch;
        }

        ClearReferenceImages();
        foreach (var refPath in entry.ReferenceImagePaths.Where(File.Exists))
        {
            ReferenceImages.Add(new ReferenceImageItem(refPath));
        }

        IsHistoryOpen = false;

        if (CanGenerate())
        {
            Status = "Re-generating from history...";
            await GenerateAsync(CancellationToken.None);
        }
        else
        {
            Status = modelMatch is null
                ? $"Parameters restored. Model \"{entry.Entry.ModelId}\" is not in the current group — select it and click Generate."
                : "Parameters restored. Click Generate to re-run.";
        }
    }

    private async Task SaveQuietlyAsync()
    {
        try
        {
            await _configStore.SaveAsync(_config);
        }
        catch (Exception ex)
        {
            Status = ex.Message;
        }
    }

    private static double ParseAspectRatio(string resolution)
    {
        if (!ResolutionValidator.IsValidCustomResolution(resolution))
        {
            return 1.0;
        }

        var parts = resolution.Split('x', 'X');
        return double.Parse(parts[0]) / Math.Max(1, double.Parse(parts[1]));
    }

    private static IEnumerable<ResolutionOption> BuildGroupedResolutionOptions(IReadOnlyList<string> values)
    {
        var remaining = values
            .Where(v => v == "auto" || ResolutionValidator.IsValidCustomResolution(v))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        yield return Header("Common");
        foreach (var value in TakeKnown(remaining,
                     "auto",
                     "2048x1152",
                     "3840x2160",
                     "1152x2048",
                     "2160x3840",
                     "2048x1536",
                     "1536x2048",
                     "1024x1024",
                     "2048x2048"))
        {
            yield return Option(value, "Common");
        }

        foreach (var group in remaining
                     .Where(v => v != "auto")
                     .GroupBy(AspectLabel)
                     .OrderBy(g => AspectOrder(g.Key)))
        {
            yield return Header(group.Key);
            foreach (var value in group.OrderByDescending(Pixels).ThenBy(v => v, StringComparer.OrdinalIgnoreCase))
            {
                yield return Option(value, group.Key);
            }
        }
    }

    private static ResolutionOption Header(string label) => new("", label, label, isHeader: true);

    private static ResolutionOption Option(string value, string group)
    {
        return new ResolutionOption(value, value, group);
    }

    private static IEnumerable<string> TakeKnown(List<string> values, params string[] preferred)
    {
        foreach (var value in preferred)
        {
            var index = values.FindIndex(v => v.Equals(value, StringComparison.OrdinalIgnoreCase));
            if (index < 0)
            {
                continue;
            }

            var actual = values[index];
            values.RemoveAt(index);
            yield return actual;
        }
    }

    private static string AspectLabel(string resolution)
    {
        var parts = resolution.Split('x', 'X');
        var width = int.Parse(parts[0]);
        var height = int.Parse(parts[1]);
        var gcd = Gcd(width, height);
        return $"{width / gcd}:{height / gcd}";
    }

    private static int AspectOrder(string label)
    {
        var order = new[] { "1:1", "16:9", "9:16", "4:3", "3:4", "3:2", "2:3", "2:1", "1:2", "21:9", "9:21", "5:4", "4:5" };
        var index = Array.IndexOf(order, label);
        return index < 0 ? int.MaxValue : index;
    }

    private static int Pixels(string resolution)
    {
        var parts = resolution.Split('x', 'X');
        return int.Parse(parts[0]) * int.Parse(parts[1]);
    }

    private static int Gcd(int a, int b)
    {
        while (b != 0)
        {
            var temp = b;
            b = a % b;
            a = temp;
        }

        return Math.Abs(a);
    }

    private async Task<bool> ConfirmGptImage2EditFallbackAsync()
    {
        if (_owner is null)
        {
            Status = "gpt-image-2 does not support true edit mode. It will use reference generation instead.";
            return false;
        }

        var dialog = new Window
        {
            Title = "gpt-image-2 Edit mode",
            Width = 460,
            Height = 245,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };

        var continueButton = new Button
        {
            Content = "Continue",
            MinWidth = 96,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center
        };
        var cancelButton = new Button
        {
            Content = "Cancel",
            MinWidth = 82,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center
        };
        continueButton.Click += (_, _) => dialog.Close(true);
        cancelButton.Click += (_, _) => dialog.Close(false);

        dialog.Content = new Border
        {
            Padding = new Thickness(22),
            Background = Brushes.White,
            Child = new StackPanel
            {
                Spacing = 14,
                Children =
                {
                    new TextBlock
                    {
                        Text = "gpt-image-2 does not support true edit mode",
                        FontSize = 18,
                        FontWeight = FontWeight.SemiBold,
                        Foreground = Brushes.Black
                    },
                    new TextBlock
                    {
                        Text = "gpt-image-2 currently cannot use /v1/images/edits. If you continue, Image2Client will use the reference-generation path instead. The image will be used as guidance, but it will not preserve the original structure as tightly as true edit mode. For closer reference matching, use gpt-image-1 or gpt-image-1.5.",
                        TextWrapping = TextWrapping.Wrap,
                        Foreground = new SolidColorBrush(Color.FromRgb(68, 76, 88)),
                        LineHeight = 20
                    },
                    new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        Spacing = 10,
                        HorizontalAlignment = HorizontalAlignment.Right,
                        Children = { cancelButton, continueButton }
                    }
                }
            }
        };

        return await dialog.ShowDialog<bool>(_owner);
    }
}
