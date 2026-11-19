using System.Text.Json;
using CCChaos.Engine.Maps;

namespace CCChaos.Game;

/// <summary>
/// Interpreta o terreno autorado no Tiled. A Engine entrega os GIDs e as propriedades tipadas;
/// o Game define quais propriedades qualificam uma célula como farmável ou escavável.
/// Runtime e validação de conteúdo usam esta mesma leitura, sem um segundo parser de mapa.
/// </summary>
internal static class TerrainSemantics
{
    public const string LayerRoleProperty = "layerRole";
    public const string TerrainLayerRole = "terrain";
    public const string TerrainProperty = "terrain";
    public const string FarmableProperty = "farmable";
    public const string DiggableProperty = "diggable";

    /// <summary>Localiza a única camada declarada como terreno; falha com contexto quando ambígua.</summary>
    public static TileLayer RequireTerrainLayer(TileMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        TileLayer? terrain = null;
        foreach (TileLayer layer in map.Layers)
        {
            if (!layer.Properties.TryGetValue(LayerRoleProperty, out JsonElement role)) continue;
            if (role.ValueKind != JsonValueKind.String)
                throw new InvalidDataException($"A propriedade '{LayerRoleProperty}' da camada '{layer.Name}' deve ser string.");
            if (!string.Equals(role.GetString(), TerrainLayerRole, StringComparison.Ordinal)) continue;
            if (terrain is not null)
                throw new InvalidDataException(
                    $"As camadas '{terrain.Name}' e '{layer.Name}' declaram '{LayerRoleProperty}' igual a '{TerrainLayerRole}'.");
            terrain = layer;
        }
        return terrain ?? throw new InvalidDataException(
            $"Nenhuma camada declara a propriedade '{LayerRoleProperty}' igual a '{TerrainLayerRole}'.");
    }

    /// <summary>Lê o terreno e as capacidades da célula; células vazias não possuem terreno.</summary>
    public static TerrainCell GetCell(TileMap map, int column, int row)
    {
        TileLayer terrain = RequireTerrainLayer(map);
        IReadOnlyDictionary<string, JsonElement> properties = map.GetTileProperties(terrain, column, row);
        if (properties.Count == 0) return TerrainCell.Empty;

        string? id = null;
        if (properties.TryGetValue(TerrainProperty, out JsonElement terrainValue))
        {
            if (terrainValue.ValueKind != JsonValueKind.String
                || string.IsNullOrWhiteSpace(terrainValue.GetString()))
            {
                throw new InvalidDataException(
                    $"O tile ({column}, {row}) da camada '{terrain.Name}' possui '{TerrainProperty}' inválido.");
            }
            id = terrainValue.GetString();
        }

        return new TerrainCell(id,
            ReadBoolean(properties, FarmableProperty, false),
            ReadBoolean(properties, DiggableProperty, false),
            !map.IsSolid(column, row));
    }

    /// <summary>Uma célula só recebe cultivo quando o terreno autorado é farmável e está livre de colisão.</summary>
    public static bool IsFarmable(TileMap map, int column, int row)
    {
        if ((uint)column >= (uint)map.Width || (uint)row >= (uint)map.Height) return false;
        TerrainCell cell = GetCell(map, column, row);
        return cell.IsFarmable;
    }

    /// <summary>Uma célula escavável exige terreno autorado e ausência de colisão estática.</summary>
    public static bool IsDiggable(TileMap map, int column, int row)
    {
        if ((uint)column >= (uint)map.Width || (uint)row >= (uint)map.Height) return false;
        TerrainCell cell = GetCell(map, column, row);
        return cell.IsDiggable;
    }

    /// <summary>Valida o contrato compartilhado usado pelo runtime e por --validate-content.</summary>
    public static void Validate(TileMap map, string sourcePath)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);

        TileLayer terrain = RequireTerrainLayer(map);
        for (int row = 0; row < map.Height; row++)
        {
            for (int column = 0; column < map.Width; column++)
            {
                IReadOnlyDictionary<string, JsonElement> properties = map.GetTileProperties(terrain, column, row);
                if (properties.Count == 0) continue;

                if (!properties.TryGetValue(TerrainProperty, out JsonElement terrainValue)
                    || terrainValue.ValueKind != JsonValueKind.String
                    || string.IsNullOrWhiteSpace(terrainValue.GetString()))
                {
                    throw new InvalidDataException(
                        $"Mapa '{sourcePath}': o tile ({column}, {row}) da camada de terreno não declara '{TerrainProperty}'.");
                }

                bool farmable = ReadBoolean(properties, FarmableProperty, false);
                bool diggable = ReadBoolean(properties, DiggableProperty, false);
                if (farmable && !diggable)
                {
                    throw new InvalidDataException(
                        $"Mapa '{sourcePath}': o tile ({column}, {row}) é farmável mas não escavável; '{FarmableProperty}' exige '{DiggableProperty}'.");
                }
            }
        }
    }

    private static bool ReadBoolean(IReadOnlyDictionary<string, JsonElement> properties, string name, bool @default)
    {
        if (!properties.TryGetValue(name, out JsonElement value)) return @default;
        if (value.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
            throw new InvalidDataException($"A propriedade '{name}' deve ser bool.");
        return value.GetBoolean();
    }
}

/// <summary>Leitura imutável do terreno autorado em uma célula.</summary>
internal readonly record struct TerrainCell(string? Id, bool Farmable, bool Diggable, bool Passable)
{
    public static TerrainCell Empty => new(null, false, false, false);

    public bool IsFarmable => Farmable && Passable;
    public bool IsDiggable => Diggable && Passable;
}
