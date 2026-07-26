using Nirengi.Core.Enums;

namespace Nirengi.Core.Entities;

/// <summary>
/// Bir Source için tek bir senkron denemesi. Dashboard'da "son çalışma" buradan gelir.
/// </summary>
public sealed class SourceRun
{
    public Guid Id { get; private set; }
    public Guid SourceId { get; private set; }
    public DateTimeOffset StartedAt { get; private set; }
    public DateTimeOffset? FinishedAt { get; private set; }
    public SourceRunStatus Status { get; private set; }
    public int ItemsFetched { get; private set; }
    public int ItemsUpserted { get; private set; }
    public int ItemsSkipped { get; private set; }
    public string? Error { get; private set; }
    public int? DurationMs { get; private set; }

    public Source Source { get; private set; } = null!;

    private SourceRun() { }

    public static SourceRun Start(Guid sourceId)
    {
        if (sourceId == Guid.Empty)
            throw new ArgumentException("SourceId boş olamaz.", nameof(sourceId));

        return new SourceRun
        {
            Id = Guid.NewGuid(),
            SourceId = sourceId,
            StartedAt = DateTimeOffset.UtcNow,
            Status = SourceRunStatus.Running
        };
    }

    public void Complete(int fetched, int upserted, int skipped)
    {
        ItemsFetched = fetched;
        ItemsUpserted = upserted;
        ItemsSkipped = skipped;
        Status = SourceRunStatus.Succeeded;
        FinishedAt = DateTimeOffset.UtcNow;
        DurationMs = (int)(FinishedAt.Value - StartedAt).TotalMilliseconds;
    }

    public void Fail(string error)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(error);
        Error = error.Length > 2000 ? error[..2000] : error;
        Status = SourceRunStatus.Failed;
        FinishedAt = DateTimeOffset.UtcNow;
        DurationMs = (int)(FinishedAt.Value - StartedAt).TotalMilliseconds;
    }
}
