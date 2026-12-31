using CCChaos.Game;
using CCChaos.Game.Calendar;
using CCChaos.Game.Economy;
using CCChaos.Game.Farming;
using CCChaos.Game.Foraging;
using System.Text.Json.Nodes;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>§12 — simulação determinística de balanceamento por estação, região, raridade e valor.</summary>
public sealed class ForagingBalanceTests(ITestOutputHelper output)
{
    private static readonly ItemCatalog Items = ForagingTestData.Items;
    private static readonly EconomyPricing Pricing = EconomyPricing.Load(Items);

    private static long SellValue(string itemId, int quantity) =>
        Pricing.GetSellPrice(Items, itemId) * quantity;

    [Fact]
    public void FullYearSimulationReportsSeasonVarietyRarityBushesRegenerationAndValue()
    {
        const ulong seed = 31;
        int bushTotal = 0, mossTotal = 0, eventDays = 0;
        long totalValue = 0;
        long referenceCropValue = 5 * Pricing.GetSellPrice(Items, "cropAProduce"); // 5 colheitas/dia
        long referenceFishValue = 2 * Pricing.GetSellPrice(Items, "salmon"); // 2 salmon/dia
        var yearlySpecies = new HashSet<string>(StringComparer.Ordinal);
        int yearlyGround = 0;
        for (int season = 0; season < 4; season++)
        {
            long seasonStart = season * 28;
            ForagingSession session = ForagingTestData.Create(seed, seasonStart);
            int groundItems = 0, groundValue = 0, spawnedDays = 0;
            var speciesCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            var zoneCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            int seasonBushes = 0, seasonMoss = 0, seasonEventDays = 0;
            for (long day = seasonStart + 1; day <= seasonStart + 28; day++)
            {
                WeatherKind weather = ValleyWeather.Forecast((uint)seed, day);
                ForagingAdvanceResult advance = session.AdvanceDay(day, weather);
                if (advance.Spawned > 0) spawnedDays++;
                if (session.IsEventActive(day)) { eventDays++; seasonEventDays++; }

                foreach (string mapId in ForagingTestData.EcologyMapIds)
                {
                    MapAssets.Definition mapDefinition = ForagingTestData.Map(mapId);
                    foreach (ActiveForageView active in session.ActiveForMap(mapId).ToArray())
                    {
                        MapAssets.ForageZoneDefinition? zone = mapDefinition.ForageZones
                            .FirstOrDefault(candidate =>
                                candidate.TileBounds.Contains(new Microsoft.Xna.Framework.Point(active.TileX, active.TileY)));
                        ForageActionOutcome outcome = session.CollectAt(active.MapId, active.TileX, active.TileY,
                            day, ForagingTestData.NewInventory(), Items);
                        if (outcome.Result != ForageActionResult.Collected) continue;
                        Assert.Equal(active.ItemId, outcome.ItemId);
                        Assert.Equal(active.Quantity, outcome.Quantity);
                        groundItems += outcome.Quantity;
                        groundValue += (int)SellValue(outcome.ItemId!, outcome.Quantity);
                        speciesCounts[outcome.ItemId!] = speciesCounts.GetValueOrDefault(outcome.ItemId!) + outcome.Quantity;
                        string zoneKind = zone?.ZoneKind ?? "unknown";
                        zoneCounts[zoneKind] = zoneCounts.GetValueOrDefault(zoneKind) + outcome.Quantity;
                        yearlySpecies.Add(outcome.ItemId!);
                    }
                }

                foreach (ForageBushView bush in session.BushesForMap(ForagingTestData.BrambleMapId, day))
                {
                    ForageActionOutcome outcome = session.CollectAt(bush.MapId, bush.TileX, bush.TileY, day,
                        ForagingTestData.NewInventory(), Items);
                    if (outcome.Result != ForageActionResult.Collected) continue;
                    seasonBushes += outcome.Quantity;
                    groundValue += (int)SellValue(outcome.ItemId!, outcome.Quantity);
                    speciesCounts[outcome.ItemId!] = speciesCounts.GetValueOrDefault(outcome.ItemId!) + outcome.Quantity;
                }

                foreach (string mapId in ForagingTestData.EcologyMapIds)
                {
                    foreach (WildTreeView tree in session.TreesForMap(mapId).Where(tree => tree.MossLevel > 0))
                    {
                        ForageActionOutcome outcome = session.CollectAt(tree.MapId, tree.TileX, tree.TileY, day,
                            ForagingTestData.NewInventory(), Items);
                        if (outcome.Result != ForageActionResult.Collected) continue;
                        seasonMoss += outcome.Quantity;
                        groundValue += (int)SellValue(outcome.ItemId!, outcome.Quantity);
                        speciesCounts[outcome.ItemId!] = speciesCounts.GetValueOrDefault(outcome.ItemId!) + outcome.Quantity;
                    }
                }
            }
            string top = speciesCounts.Count == 0 ? "-" :
                speciesCounts.OrderByDescending(pair => pair.Value).ThenBy(pair => pair.Key, StringComparer.Ordinal).First().Key;
            int topCount = speciesCounts.Count == 0 ? 0 : speciesCounts.Values.Max();
            int topShare = groundItems == 0 ? 0 : (int)Math.Round(100.0 * topCount / groundItems);
            output.WriteLine(
                $"estação {season}: coletados/dia={groundItems / 28.0:F1} valor/dia={groundValue / 28.0:F1} " +
                $"espécies={speciesCounts.Count} top={top}({topShare}%) dias_com_spawn={spawnedDays}/28 " +
                $"arbustos={seasonBushes} musgo={seasonMoss} evento_dias={seasonEventDays} " +
                $"total_estacao={groundItems} valor_estacao={groundValue}");
            output.WriteLine("  por item: " + string.Join(", ", speciesCounts.OrderBy(pair => pair.Key, StringComparer.Ordinal)
                .Select(pair => $"{pair.Key}={pair.Value}")));
            output.WriteLine("  por zona: " + string.Join(", ", zoneCounts.OrderBy(pair => pair.Key, StringComparer.Ordinal)
                .Select(pair => $"{pair.Key}={pair.Value}")));

            Assert.True(groundItems > 0, $"estação {season} sem coleta");
            Assert.True(spawnedDays >= 8, $"estação {season} com poucos dias de spawn: {spawnedDays}");
            Assert.True(speciesCounts.Count >= 3, $"estação {season} com variedade baixa: {speciesCounts.Count}");
            Assert.True(topShare <= 70, $"estação {season} concentrada em {top}: {topShare}%");
            // A janela de outono começa no índice 56 (dia 1), capturado no fim da estação 1 e no início da 2.
            if (season == 0) Assert.Equal(56, seasonBushes);
            if (season == 1) Assert.Equal(4, seasonBushes);
            if (season == 2) Assert.Equal(52, seasonBushes);
            if (season == 3) Assert.Equal(22, seasonBushes);
            totalValue += groundValue;
            yearlyGround += groundItems;
            bushTotal += seasonBushes;
            mossTotal += seasonMoss;
        }
        output.WriteLine($"ano: itens_coletados={yearlyGround} valor={totalValue} valor/dia={totalValue / 112.0:F1} " +
            $"espécies_anuais={yearlySpecies.Count} arbustos={bushTotal} musgo={mossTotal} evento_dias={eventDays} " +
            $"ref_agricultura_dia={referenceCropValue} ref_pesca_dia={referenceFishValue}");
        output.WriteLine("espécies anuais: " + string.Join(", ", yearlySpecies.OrderBy(id => id, StringComparer.Ordinal)));
        Assert.Equal(134, bushTotal); // 56 + 4 + 52 + 22 arbustos carregados nas janelas
        Assert.True(yearlySpecies.Count >= 10, $"variedade anual baixa: {yearlySpecies.Count}");
        Assert.True(yearlySpecies.Count(id => id is "tideGlass" or "sunPeach" or "snowTrumpet" or "amberMorel") >= 2);
        Assert.True(totalValue / 112.0 < referenceFishValue * 2 + referenceCropValue * 2);
        // Regeneração: coleta diária não esgota o orçamento nem impede novos spawns nos dias seguintes.
        ForagingSession regen = ForagingTestData.Create(seed, 0);
        int spawnDays = 0;
        for (long day = 1; day <= 28; day++)
        {
            ForagingAdvanceResult result = regen.AdvanceDay(day, WeatherKind.Sunny);
            if (result.Spawned > 0) spawnDays++;
            foreach (string mapId in ForagingTestData.EcologyMapIds)
                foreach (ActiveForageView active in regen.ActiveForMap(mapId).ToArray())
                    Assert.Equal(ForageActionResult.Collected, regen.CollectAt(active.MapId, active.TileX,
                        active.TileY, day, ForagingTestData.NewInventory(), Items).Result);
        }
        Assert.True(spawnDays >= 8);
        output.WriteLine($"regeneração: dias_com_spawn={spawnDays}/28");
    }

    [Fact]
    public void SmallAndLargeMapProfilesScaleBudgetWhileIgnoringAccumulatesBounded()
    {
        ForagingCatalog small = ForagingTestData.MutateCatalog(root =>
        {
            foreach (JsonNode? map in root["maps"]!.AsArray())
            {
                if (map is null) continue;
                map["dailyBudget"] = 2;
                map["weeklyBudget"] = 6;
                map["maxActive"] = 6;
            }
        });
        int largeTotal = SimulateCollection(ForagingTestData.Catalog, 28, collect: true);
        int smallTotal = SimulateCollection(small, 28, collect: true);
        output.WriteLine($"perfis de mapa (28 dias): grande={largeTotal} pequeno={smallTotal}");
        Assert.True(largeTotal > smallTotal);
        Assert.InRange(smallTotal, 1, 168);
        Assert.InRange(largeTotal, 1, 500);
        Assert.True(largeTotal >= smallTotal * 2);

        // Ignorar a região: acúmulo limitado por maxActive e expiração, sem crescimento ilimitado.
        ForagingSession ignored = ForagingTestData.Create(seed: 31, startingDay: 0);
        int maxActive = 0, expired = 0;
        for (long day = 1; day <= 28; day++)
        {
            ForagingAdvanceResult result = ignored.AdvanceDay(day, WeatherKind.Sunny);
            expired += result.Expired;
            int activeNow = ForagingTestData.EcologyMapIds.Sum(mapId => ignored.ActiveForMap(mapId).Count);
            maxActive = Math.Max(maxActive, activeNow);
            Assert.True(activeNow <= 104);
        }
        output.WriteLine($"ignorando região (28 dias): max_active={maxActive} expirados={expired} " +
            $"ativos_finais={ForagingTestData.EcologyMapIds.Sum(mapId => ignored.ActiveForMap(mapId).Count)}");
        Assert.InRange(maxActive, 1, 104);
        Assert.True(expired > 0);
    }

    private static int SimulateCollection(ForagingCatalog catalog, int days, bool collect)
    {
        ForagingSession session = ForagingSession.CreateStarting(catalog, ForagingTestData.Maps, 31, 0);
        int total = 0;
        for (long day = 1; day <= days; day++)
        {
            ForagingAdvanceResult result = session.AdvanceDay(day, WeatherKind.Sunny);
            if (!collect) { total += result.Spawned; continue; }
            foreach (string mapId in ForagingTestData.EcologyMapIds)
                foreach (ActiveForageView item in session.ActiveForMap(mapId).ToArray())
                {
                    ForageActionOutcome outcome = session.CollectAt(item.MapId, item.TileX, item.TileY,
                        day, ForagingTestData.NewInventory(), Items);
                    if (outcome.Result == ForageActionResult.Collected) total += outcome.Quantity;
                }
        }
        return total;
    }
}
