namespace Image2Client.Core.History;

public sealed record HistoryEntry
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;
    public string Prompt { get; init; } = "";
    public string ModelId { get; init; } = "";
    public string Resolution { get; init; } = "";
    public string Quality { get; init; } = "";
    public bool UseEditMode { get; init; }
    public string GroupName { get; init; } = "";
    public string BaseUrl { get; init; } = "";
    public string ResultFileName { get; init; } = "result.png";
    public List<string> ReferenceFileNames { get; init; } = [];
    public string ResultMimeType { get; init; } = "image/png";
}
