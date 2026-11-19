using System.Text.Json;
using System.Text.Json.Serialization;

namespace CCChaos.Game.Farming;

/// <summary>Região retangular farmável autorada, em coordenadas de tile.</summary>
internal sealed class FarmRegionDefinition
{
    public string Id { get; }
    public string AreaId { get; }
    public int TileX { get; }
    public int TileY { get; }
    public int Width { get; }
    public int Height { get; }
    public int TileCount { get; }

    internal FarmRegionDefinition(string id, string areaId, int tileX, int tileY, int width, int height)
    {
        Id = id;
        AreaId = areaId;
        TileX = tileX;
        TileY = tileY;
        Width = width;
        Height = height;
        TileCount = checked(width * height);
    }

    public bool Contains(int tileX, int tileY) =>
        tileX >= TileX && tileX < TileX + Width && tileY >= TileY && tileY < TileY + Height;

    internal bool Overlaps(FarmRegionDefinition other) =>
        AreaId == other.AreaId
        && TileX < other.TileX + other.Width
        && TileX + Width > other.TileX
        && TileY < other.TileY + other.Height
        && TileY + Height > other.TileY;
}

/// <summary>
/// Configuração de farming lida de Data/farmland.json. O comprimento do dia é expresso em
/// ticks simulados de 100 ns, coerente com SimulationClock.
/// </summary>
internal sealed class FarmlandCatalog
{
    public const int MaximumRegions = 16;
    public const int MaximumRegionTiles = 4096;
    public const int MaximumTotalTiles = 16384;
    public const long MinimumDayLengthWorldTicks = TimeSpan.TicksPerMinute;

    private readonly IReadOnlyList<FarmRegionDefinition> _regions;

    public long DayLengthWorldTicks { get; }
    public IReadOnlyList<FarmRegionDefinition> Regions => _regions;

    private FarmlandCatalog(long dayLengthWorldTicks, FarmRegionDefinition[] regions)
    {
        DayLengthWorldTicks = dayLengthWorldTicks;
        _regions = Array.AsReadOnly(regions);
    }

    public bool HasArea(string areaId) => _regions.Any(region => region.AreaId == areaId);

    public FarmRegionDefinition? FindRegion(string areaId, int tileX, int tileY)
    {
        foreach (FarmRegionDefinition region in _regions)
            if (region.AreaId == areaId && region.Contains(tileX, tileY)) return region;
        return null;
    }

    internal static FarmlandCatalog ReadDocument(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        };
        FarmlandDocument document = JsonSerializer.Deserialize<FarmlandDocument>(stream, options)
            ?? throw new JsonException("A configuração de farmland está vazia.");
        if (document.DayLengthWorldTicks < MinimumDayLengthWorldTicks)
            throw new JsonException($"dayLengthWorldTicks deve ser pelo menos {MinimumDayLengthWorldTicks} ticks.");
        ArgumentNullException.ThrowIfNull(document.Regions);
        if (document.Regions.Length is 0 or > MaximumRegions)
            throw new JsonException($"farmland.json deve conter entre 1 e {MaximumRegions} regiões.");

        var regions = new FarmRegionDefinition[document.Regions.Length];
        var ids = new HashSet<string>(StringComparer.Ordinal);
        long totalTiles = 0;
        for (int index = 0; index < document.Regions.Length; index++)
        {
            FarmRegionEntry entry = document.Regions[index] ?? throw new JsonException($"Região nula no índice {index}.");
            string location = $"regions[{index}]";
            if (!FarmingIdentifier.IsValid(entry.Id, allowDot: true))
                throw new JsonException($"{location}: id inválido: '{entry.Id}'.");
            if (!ids.Add(entry.Id!))
                throw new JsonException($"ID de região repetido: '{entry.Id}'.");
            if (string.IsNullOrWhiteSpace(entry.AreaId) || !FarmingIdentifier.IsValid(entry.AreaId, allowDot: true))
                throw new JsonException($"A região '{entry.Id}' precisa de areaId válido.");
            if (entry.TileX < 0 || entry.TileY < 0)
                throw new JsonException($"A região '{entry.Id}' não pode ter coordenadas negativas.");
            if (entry.Width <= 0 || entry.Height <= 0)
                throw new JsonException($"A região '{entry.Id}' precisa de largura e altura positivas.");
            if ((long)entry.TileX + entry.Width > int.MaxValue || (long)entry.TileY + entry.Height > int.MaxValue)
                throw new JsonException($"A região '{entry.Id}' excede as coordenadas inteiras suportadas.");
            long tileCount = (long)entry.Width * entry.Height;
            if (tileCount > MaximumRegionTiles)
                throw new JsonException($"A região '{entry.Id}' excede {MaximumRegionTiles} tiles.");
            totalTiles += tileCount;
            if (totalTiles > MaximumTotalTiles)
                throw new JsonException($"farmland.json excede {MaximumTotalTiles} tiles no total.");

            regions[index] = new FarmRegionDefinition(entry.Id!, entry.AreaId, entry.TileX, entry.TileY,
                entry.Width, entry.Height);
        }

        for (int first = 0; first < regions.Length; first++)
            for (int second = first + 1; second < regions.Length; second++)
                if (regions[first].Overlaps(regions[second]))
                    throw new JsonException($"As regiões '{regions[first].Id}' e '{regions[second].Id}' se sobrepõem.");

        return new FarmlandCatalog(document.DayLengthWorldTicks, regions);
    }

    internal sealed class FarmlandDocument
    {
        public required long DayLengthWorldTicks { get; init; }
        public required FarmRegionEntry[] Regions { get; init; }
    }

    internal sealed class FarmRegionEntry
    {
        public required string Id { get; init; }
        public required string AreaId { get; init; }
        public required int TileX { get; init; }
        public required int TileY { get; init; }
        public required int Width { get; init; }
        public required int Height { get; init; }
    }
}
