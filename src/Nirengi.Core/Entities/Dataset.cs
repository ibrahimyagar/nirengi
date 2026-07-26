namespace Nirengi.Core.Entities;

/// <summary>
/// Bir kaynaktaki mantıksal veri seti (ör. "tuik-egitim-istatistikleri").
/// </summary>
public sealed class Dataset
{
    public Guid Id { get; private set; }
    public Guid SourceId { get; private set; }
    public string Code { get; private set; } = null!;
    public string Title { get; private set; } = null!;
    public string? Description { get; private set; }
    public string? Category { get; private set; }
    public string? License { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public Source Source { get; private set; } = null!;
    public ICollection<DataRecord> Records { get; private set; } = new List<DataRecord>();

    private Dataset() { }

    public static Dataset Create(
        Guid sourceId,
        string code,
        string title,
        string? description = null,
        string? category = null,
        string? license = null)
    {
        if (sourceId == Guid.Empty)
            throw new ArgumentException("SourceId boş olamaz.", nameof(sourceId));
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);

        return new Dataset
        {
            Id = Guid.NewGuid(),
            SourceId = sourceId,
            Code = code.Trim().ToLowerInvariant(),
            Title = title.Trim(),
            Description = description?.Trim(),
            Category = category?.Trim(),
            License = license?.Trim(),
            UpdatedAt = DateTimeOffset.UtcNow
        };
    }

    public void Touch(string? title = null, string? description = null, string? category = null)
    {
        if (!string.IsNullOrWhiteSpace(title))
            Title = title.Trim();
        if (description is not null)
            Description = description.Trim();
        if (category is not null)
            Category = category.Trim();
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
