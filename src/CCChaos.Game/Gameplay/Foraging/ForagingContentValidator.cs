using CCChaos.Game.Calendar;
using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;

namespace CCChaos.Game.Foraging;

internal sealed record ForagingContentError(string Name, string Message);

/// <summary>Validação cruzada de foraging.json com itens e mapas Tiled autorados.</summary>
internal static class ForagingContentValidator
{
    public static IReadOnlyList<ForagingContentError> Validate(ForagingCatalog catalog, ItemCatalog items,
        IReadOnlyList<MapAssets.Definition> maps)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(maps);
        var errors = new List<ForagingContentError>();
        var mapById = new Dictionary<string, MapAssets.Definition>(StringComparer.Ordinal);
        foreach (MapAssets.Definition map in maps) mapById.TryAdd(map.Id, map);

        foreach (ForageItemDefinition definition in catalog.Items)
        {
            if (!items.TryGet(definition.Id, out ItemDefinition? item) || item is null)
            {
                errors.Add(new(definition.Id, "Item de coleta não existe em items.json."));
                continue;
            }
            if (item.Category != ItemCategory.Forage)
                errors.Add(new(definition.Id, "Item listado em foraging.json precisa ter categoria forage."));
            if (definition.UsageTags.Contains("future", StringComparer.Ordinal))
                errors.Add(new(definition.Id, "Tag 'future' é reservada para metadados de integração."));
        }
        foreach (ItemDefinition item in items.Items)
        {
            if (item.Category == ItemCategory.Forage && !catalog.TryGetItem(item.Id, out _))
                errors.Add(new(item.Id, "Item forage de items.json precisa estar declarado em foraging.json."));
        }

        if (!catalog.TryGetItem(ForagingCatalog.MossItemId, out _))
            errors.Add(new(ForagingCatalog.MossItemId, "foraging.json precisa declarar o item de musgo."));

        foreach (string speciesItemId in catalog.BushSpecies.Select(species => species.ItemId)
            .Concat(catalog.TreeSpecies.SelectMany(species => new[] { species.SeedItemId }))
            .Concat(catalog.Maps.SelectMany(map => map.PoolList)
                .SelectMany(pool => pool.Entries).Select(entry => entry.ItemId)))
        {
            if (!catalog.TryGetItem(speciesItemId, out _))
                errors.Add(new(speciesItemId, "Recurso de forragem referencia item sem metadados de coleta."));
        }

        var globalEntities = new HashSet<string>(StringComparer.Ordinal);
        foreach (MapAssets.Definition map in maps)
        {
            foreach (MapAssets.NpcDefinition npc in map.Npcs) globalEntities.Add(npc.Id);
            foreach (MapAssets.PropPlacement prop in map.Props) globalEntities.Add(prop.Id);
            if (map.TrainingDummy is { } dummy) globalEntities.Add(dummy.Id);
        }
        globalEntities.Add("player");

        foreach (ForageMapDefinition config in catalog.Maps)
        {
            if (!mapById.TryGetValue(config.MapId, out MapAssets.Definition? map) || map is null)
            {
                errors.Add(new(config.MapId, "Mapa declarado em foraging.json não existe."));
                continue;
            }
            if (map.Climate != AreaClimate.Outdoor)
                errors.Add(new(config.MapId, "Coleta silvestre exige mapa outdoor."));
            if (config.PoolList.Length == 0)
                errors.Add(new(config.MapId, "Mapa de coleta exige ao menos um pool."));
            foreach (ForagePoolDefinition pool in config.PoolList)
            {
                if (!map.ForageZones.Any(zone => zone.ZoneKind == pool.ZoneKind))
                    errors.Add(new($"{config.MapId}.{pool.Id}",
                        $"Pool exige zona '{pool.ZoneKind}' no mapa."));
                if (pool.TerrainTags.Any(tag => !EnumerateTerrains(map).Contains(tag, StringComparer.Ordinal)))
                    errors.Add(new($"{config.MapId}.{pool.Id}",
                        "Pool referencia terreno que não existe no mapa."));
                bool seasonUsable = false;
                foreach (ForageSpawnEntry entry in pool.Entries)
                {
                    if (!catalog.TryGetItem(entry.ItemId, out _))
                        errors.Add(new($"{config.MapId}.{pool.Id}",
                            $"Entrada referencia item sem metadados: '{entry.ItemId}'."));
                    foreach (int season in entry.Seasons)
                    {
                        if (!pool.Seasons.Contains(season)) continue;
                        if (entry.EventOnly && !catalog.Event.Seasons.Contains(season)) continue;
                        seasonUsable = true;
                    }
                }
                if (!seasonUsable)
                    errors.Add(new($"{config.MapId}.{pool.Id}",
                        "Pool não possui entradas utilizáveis em nenhuma estação declarada."));
            }
        }

        var sourcedItems = new HashSet<string>(StringComparer.Ordinal);
        foreach (ForagePoolDefinition pool in catalog.Maps.SelectMany(map => map.PoolList))
        foreach (ForageSpawnEntry entry in pool.Entries) sourcedItems.Add(entry.ItemId);
        foreach (ForageBushSpecies bush in catalog.BushSpecies) sourcedItems.Add(bush.ItemId);
        foreach (ForageTreeSpecies tree in catalog.TreeSpecies)
            if (tree.SeedDropChancePercent > 0) sourcedItems.Add(tree.SeedItemId);
        sourcedItems.Add(ForagingCatalog.MossItemId);
        foreach (ForageItemDefinition definition in catalog.Items)
            if (!sourcedItems.Contains(definition.Id))
                errors.Add(new(definition.Id, "Item de coleta não possui fonte alcançável declarada."));

        foreach (ForageBushSpecies species in catalog.BushSpecies)
        {
            if (!items.TryGet(species.ItemId, out ItemDefinition? item) || item is null || item.Category != ItemCategory.Forage)
                errors.Add(new(species.Id, "Arbusto precisa produzir item forage existente."));
            if (species.Windows.Length == 0)
                errors.Add(new(species.Id, "Arbusto precisa de janela sazonal."));
        }

        foreach (ForageTreeSpecies species in catalog.TreeSpecies)
        {
            if (!items.TryGet(species.SeedItemId, out ItemDefinition? seed) || seed is null || seed.Category != ItemCategory.Forage)
                errors.Add(new(species.Id, "Semente de árvore silvestre precisa ser item forage."));
            foreach (string baseItem in new[] { species.WoodItemId, species.SapItemId })
                if (!items.TryGet(baseItem, out _))
                    errors.Add(new(species.Id, $"Item base ausente para árvore silvestre: '{baseItem}'."));
            foreach (string future in species.FutureTapperProducts)
                if (string.IsNullOrWhiteSpace(future))
                    errors.Add(new(species.Id, "Metadado futuro de tapper não pode ser vazio."));
            if (species.MatureStage != species.GrowthDaysPerStage.Length
                || species.GrowthDaysPerStage.Any(days => days <= 0))
                errors.Add(new(species.Id, "Estágios de crescimento não correspondem à maturidade."));
        }

        foreach (MapAssets.Definition map in maps)
        {
            var zoneIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (MapAssets.ForageZoneDefinition zone in map.ForageZones)
            {
                if (!zoneIds.Add(zone.Id))
                    errors.Add(new($"{map.Id}.{zone.Id}", "ID de zona de coleta repetido no mapa."));
                if (string.IsNullOrWhiteSpace(zone.ZoneKind))
                    errors.Add(new($"{map.Id}.{zone.Id}", "Zona de coleta sem zoneKind."));
                if (zone.TileBounds.Left < 0 || zone.TileBounds.Top < 0
                    || zone.TileBounds.Right > map.Map.Width || zone.TileBounds.Bottom > map.Map.Height
                    || zone.TileBounds.Width <= 0 || zone.TileBounds.Height <= 0)
                    errors.Add(new($"{map.Id}.{zone.Id}", "Zona de coleta fora dos limites do mapa."));
            }
            var occupiedTiles = new HashSet<Point>();
            foreach (MapAssets.ForageBushDefinition bush in map.ForageBushes)
            {
                if (!catalog.TryGetBush(bush.SpeciesId, out _))
                    errors.Add(new(bush.EntityId, $"Arbusto usa espécie desconhecida '{bush.SpeciesId}'."));
                if (!globalEntities.Add(bush.EntityId))
                    errors.Add(new(bush.EntityId, "EntityId de arbusto repetido/globalmente conflitante."));
                ValidatePoint(map, bush.EntityId, bush.TileX, bush.TileY, occupiedTiles, errors);
            }
            foreach (MapAssets.ForageTreeDefinition tree in map.ForageTrees)
            {
                if (!catalog.TryGetTree(tree.SpeciesId, out ForageTreeSpecies? species) || species is null)
                {
                    errors.Add(new(tree.EntityId, $"Árvore silvestre usa espécie desconhecida '{tree.SpeciesId}'."));
                    continue;
                }
                if (!globalEntities.Add(tree.EntityId))
                    errors.Add(new(tree.EntityId, "EntityId de árvore silvestre repetido/globalmente conflitante."));
                if (!ValidatePoint(map, tree.EntityId, tree.TileX, tree.TileY, occupiedTiles, errors))
                    continue;
                if (tree.InitialStage is < 0 or > 6 || tree.InitialStage > species.MatureStage)
                    errors.Add(new(tree.EntityId, "Estágio inicial de árvore silvestre inválido."));
                string terrain = TerrainSemantics.GetCell(map.Map, tree.TileX, tree.TileY).Id ?? "";
                if (!species.ValidTerrains.Contains(terrain, StringComparer.Ordinal))
                    errors.Add(new(tree.EntityId, "Terreno incompatível com a espécie de árvore silvestre."));
                MapAssets.ForageZoneDefinition? zone = map.ForageZones.FirstOrDefault(candidate =>
                    candidate.TileBounds.Contains(tree.TileX, tree.TileY));
                if (zone is null || !species.ValidZoneKinds.Contains(zone.ZoneKind, StringComparer.Ordinal))
                    errors.Add(new(tree.EntityId, "Árvore silvestre precisa estar em zona compatível com a espécie."));
            }
        }
        return errors;
    }

    private static bool ValidatePoint(MapAssets.Definition map, string id, int tileX, int tileY,
        HashSet<Point> occupied, List<ForagingContentError> errors)
    {
        if (tileX < 0 || tileY < 0 || tileX >= map.Map.Width || tileY >= map.Map.Height)
        {
            errors.Add(new(id, "Posição fora dos limites do mapa."));
            return false;
        }
        if (!occupied.Add(new Point(tileX, tileY)))
            errors.Add(new(id, "Duas fontes persistentes ocupam o mesmo tile."));
        if (map.Map.IsSolid(tileX, tileY))
            errors.Add(new(id, "Fonte persistente não pode ficar sobre tile sólido."));
        Vector2 tile = new(tileX * map.Map.TileSize.X, tileY * map.Map.TileSize.Y);
        if (map.Spawns.Values.Any(spawn => Math.Abs(spawn.X - tile.X) < 16 && Math.Abs(spawn.Y - tile.Y) < 16))
            errors.Add(new(id, "Fonte persistente não pode ocupar um spawn."));
        foreach (MapAssets.Transition transition in map.Transitions)
        {
            RectangleFLike region = new(transition.Region.Position.X, transition.Region.Position.Y,
                transition.Region.Size.X, transition.Region.Size.Y);
            if (region.Intersects(tile.X, tile.Y, 16, 16))
                errors.Add(new(id, "Fonte persistente não pode ocupar uma transição."));
        }
        foreach (MapAssets.PropPlacement prop in map.Props)
        {
            RectangleFLike footprint = new(prop.Position.X, prop.Position.Y,
                prop.Definition.FootprintSize.X, prop.Definition.FootprintSize.Y);
            if (footprint.Intersects(tile.X, tile.Y, 16, 16))
                errors.Add(new(id, $"Fonte persistente não pode ocupar o prop '{prop.Id}'."));
        }
        foreach (MapAssets.NpcDefinition npc in map.Npcs)
        {
            if (Math.Abs(npc.Position.X - tile.X) < 16 && Math.Abs(npc.Position.Y - tile.Y) < 16)
                errors.Add(new(id, $"Fonte persistente não pode ocupar o NPC '{npc.Id}'."));
        }
        if (map.TrainingDummy is MapAssets.TrainingDummyPlacement dummy)
        {
            RectangleFLike footprint = new(dummy.Position.X, dummy.Position.Y, dummy.Size.X, dummy.Size.Y);
            if (footprint.Intersects(tile.X, tile.Y, 16, 16))
                errors.Add(new(id, "Fonte persistente não pode ocupar o boneco de treino."));
        }
        if (map.SleepPoint is Vector2 sleep
            && new RectangleFLike(sleep.X, sleep.Y, 16, 16).Intersects(tile.X, tile.Y, 16, 16))
            errors.Add(new(id, "Fonte persistente não pode ocupar o ponto de sono."));
        return true;
    }

    private static IEnumerable<string> EnumerateTerrains(MapAssets.Definition map)
    {
        var terrains = new HashSet<string>(StringComparer.Ordinal);
        for (int y = 0; y < map.Map.Height; y++)
        for (int x = 0; x < map.Map.Width; x++)
            if (TerrainSemantics.GetCell(map.Map, x, y).Id is string terrain) terrains.Add(terrain);
        return terrains;
    }

    private readonly record struct RectangleFLike(float X, float Y, float Width, float Height)
    {
        public bool Intersects(float x, float y, float width, float height) =>
            X < x + width && X + Width > x && Y < y + height && Y + Height > y;
    }
}
