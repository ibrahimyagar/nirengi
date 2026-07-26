namespace Nirengi.Core.Entities;

/// <summary>
/// İlçe mahallesi. Record'lar ve göstergeler buraya bağlanır.
/// </summary>
public sealed class Neighborhood
{
    public Guid Id { get; private set; }
    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public int? Population { get; private set; }
    public double? AreaKm2 { get; private set; }

    public ICollection<DataRecord> Records { get; private set; } = new List<DataRecord>();

    private Neighborhood() { }

    public static Neighborhood Create(string code, string name, int? population = null, double? areaKm2 = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return new Neighborhood
        {
            Id = Guid.NewGuid(),
            Code = code.Trim().ToLowerInvariant(),
            Name = name.Trim(),
            Population = population,
            AreaKm2 = areaKm2
        };
    }

    public void UpdateStats(int? population, double? areaKm2)
    {
        Population = population;
        AreaKm2 = areaKm2;
    }
}
