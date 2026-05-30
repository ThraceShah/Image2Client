using System.Text.Json;
using Image2Client.Core.Json;

namespace Image2Client.Core.History;

public sealed class HistoryStore
{
    private readonly string _historyDirectory;

    public HistoryStore(string historyDirectory)
    {
        _historyDirectory = historyDirectory;
    }

    public string HistoryDirectory => _historyDirectory;

    private string GetIndexPath() => Path.Combine(_historyDirectory, "index.json");
    private string GetEntryDirectory(string id) => Path.Combine(_historyDirectory, id);

    public async Task<IReadOnlyList<HistoryEntry>> LoadAsync(CancellationToken cancellationToken = default)
    {
        var indexPath = GetIndexPath();
        if (!File.Exists(indexPath))
        {
            return [];
        }

        try
        {
            await using var stream = File.OpenRead(indexPath);
            var entries = await JsonSerializer.DeserializeAsync(
                stream,
                AppJsonContext.Default.ListHistoryEntry,
                cancellationToken);
            return entries ?? [];
        }
        catch
        {
            return [];
        }
    }

    public async Task<HistoryEntry> SaveEntryAsync(
        string prompt,
        string modelId,
        string resolution,
        string quality,
        bool useEditMode,
        string groupName,
        string baseUrl,
        byte[] resultBytes,
        string resultMimeType,
        IEnumerable<string> referencePaths,
        CancellationToken cancellationToken = default)
    {
        var id = Guid.NewGuid().ToString("N");
        var entryDir = GetEntryDirectory(id);
        Directory.CreateDirectory(entryDir);

        var resultExt = MimeTypeToExtension(resultMimeType);
        var resultFileName = $"result{resultExt}";
        await File.WriteAllBytesAsync(Path.Combine(entryDir, resultFileName), resultBytes, cancellationToken);

        var refFileNames = new List<string>();
        var index = 0;
        foreach (var refPath in referencePaths)
        {
            if (!File.Exists(refPath))
            {
                continue;
            }

            var refExt = Path.GetExtension(refPath);
            var refFileName = $"ref_{index}{refExt}";
            File.Copy(refPath, Path.Combine(entryDir, refFileName), overwrite: true);
            refFileNames.Add(refFileName);
            index++;
        }

        var entry = new HistoryEntry
        {
            Id = id,
            Timestamp = DateTimeOffset.UtcNow,
            Prompt = prompt,
            ModelId = modelId,
            Resolution = resolution,
            Quality = quality,
            UseEditMode = useEditMode,
            GroupName = groupName,
            BaseUrl = baseUrl,
            ResultFileName = resultFileName,
            ReferenceFileNames = refFileNames,
            ResultMimeType = resultMimeType
        };

        var existing = await LoadAsync(cancellationToken);
        var updated = new List<HistoryEntry>(existing.Count + 1) { entry };
        updated.AddRange(existing);
        await WriteIndexAtomicAsync(updated, cancellationToken);

        return entry;
    }

    public async Task DeleteEntryAsync(string id, CancellationToken cancellationToken = default)
    {
        await DeleteEntriesAsync([id], cancellationToken);
    }

    public async Task DeleteEntriesAsync(IEnumerable<string> ids, CancellationToken cancellationToken = default)
    {
        var idSet = ids.ToHashSet();
        var existing = await LoadAsync(cancellationToken);
        var updated = existing.Where(e => !idSet.Contains(e.Id)).ToList();

        foreach (var id in idSet)
        {
            var dir = GetEntryDirectory(id);
            if (Directory.Exists(dir))
            {
                Directory.Delete(dir, recursive: true);
            }
        }

        await WriteIndexAtomicAsync(updated, cancellationToken);
    }

    public async Task ClearAllAsync(CancellationToken cancellationToken = default)
    {
        if (Directory.Exists(_historyDirectory))
        {
            Directory.Delete(_historyDirectory, recursive: true);
        }

        Directory.CreateDirectory(_historyDirectory);
        await WriteIndexAtomicAsync([], cancellationToken);
    }

    private async Task WriteIndexAtomicAsync(List<HistoryEntry> entries, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(_historyDirectory);
        var indexPath = GetIndexPath();
        var tempPath = indexPath + ".tmp";
        try
        {
            await using (var stream = File.Create(tempPath))
            {
                await JsonSerializer.SerializeAsync(
                    stream,
                    entries,
                    AppJsonContext.Default.ListHistoryEntry,
                    cancellationToken);
            }

            File.Move(tempPath, indexPath, overwrite: true);
        }
        catch
        {
            try { File.Delete(tempPath); } catch { /* ignore */ }
            throw;
        }
    }

    private static string MimeTypeToExtension(string mimeType) => mimeType switch
    {
        "image/jpeg" => ".jpg",
        "image/webp" => ".webp",
        "image/gif" => ".gif",
        _ => ".png"
    };
}
