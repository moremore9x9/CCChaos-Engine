using System.Diagnostics;
using CCChaos.Game;
using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>
/// Carga representativa do Stage 17D: ocupa as 24 células da região autorada do Pátio e
/// percorre o ciclo completo (preparo, plantio, rega, dias, colheita, regrowth, UI e
/// round-trip de save). Não substitui o perfil gráfico; serve como regressão determinística
/// do custo de processamento diário e da coerência do inventário.
/// </summary>
public sealed class FarmingWorkloadTests
{
    private const string AreaId = "courtyard";
    private const int FirstTileX = 12;
    private const int FirstTileY = 20;
    private const int Width = 6;
    private const int Height = 4;
    private const int CellCount = Width * Height;
    private const int CropACells = 12;

    private readonly ITestOutputHelper _output;

    public FarmingWorkloadTests(ITestOutputHelper output) => _output = output;

    [Fact]
    public void TwentyFourCellWorkloadCompletesTheFullCycleAndSaveRoundTrip()
    {
        ItemCatalog items = FarmingTestData.Items();
        CropCatalog crops = FarmingTestData.Crops();
        FarmlandCatalog farmland = FarmingTestData.Farmland();
        FarmingMessages messages = FarmingTestData.Messages();
        FarmingSession session = FarmingSession.CreateStarting(items, crops, farmland, messages);

        // A composição inicial tem 6 sementes A e 4 B; a carga usa as 24 células.
        Assert.Equal(14, session.Inventory.Add(FarmingItemIds.CropASeed, 14, items));
        Assert.Equal(20, session.Inventory.Add(FarmingItemIds.CropBSeed, 20, items));

        var ui = new DemoUiState(new Point(480, 270));
        ui.RefreshInventory(session.Inventory, items);
        Assert.Equal("20", ui.HotbarEntries[4].Quantity);
        Assert.Equal("24", ui.HotbarEntries[5].Quantity);

        var cells = new List<(int X, int Y)>(CellCount);
        for (int y = FirstTileY; y < FirstTileY + Height; y++)
            for (int x = FirstTileX; x < FirstTileX + Width; x++)
                cells.Add((x, y));
        Assert.Equal(CellCount, cells.Count);

        for (int index = 0; index < cells.Count; index++)
        {
            Assert.Equal(FarmingActionStatus.Success,
                session.UseTool(AreaId, cells[index].X, cells[index].Y, FarmingItemIds.Hoe).Status);
        }

        for (int index = 0; index < cells.Count; index++)
        {
            string seed = index < CropACells ? FarmingItemIds.CropASeed : FarmingItemIds.CropBSeed;
            Assert.Equal(FarmingActionStatus.Success,
                session.Plant(AreaId, cells[index].X, cells[index].Y, seed).Status);
        }

        Assert.Equal(8, session.Inventory.Count(FarmingItemIds.CropASeed));
        Assert.Equal(12, session.Inventory.Count(FarmingItemIds.CropBSeed));
        ui.RefreshInventory(session.Inventory, items);
        Assert.Equal("8", ui.HotbarEntries[4].Quantity);
        Assert.Equal("12", ui.HotbarEntries[5].Quantity);

        var dayWatch = Stopwatch.StartNew();
        for (int day = 0; day < 4; day++)
        {
            WaterAll(session, cells);
            session.AdvanceToDay(session.LastProcessedDay + 1);
        }
        dayWatch.Stop();
        _output.WriteLine($"Quatro limites de dia para {CellCount} células: {dayWatch.Elapsed.TotalMilliseconds:F2} ms.");
        Assert.True(dayWatch.Elapsed < TimeSpan.FromSeconds(5),
            $"O processamento de quatro dias para {CellCount} células excedeu a guarda de 5 s.");

        foreach ((int x, int y) in cells)
        {
            FarmTileState tile = session.State.GetTile(AreaId, x, y);
            Assert.True(tile.IsMature(crops), $"A célula ({x}, {y}) deveria estar madura.");
            Assert.False(tile.IsWatered);
        }

        for (int index = 0; index < cells.Count; index++)
        {
            FarmingActionResult result = session.Harvest(AreaId, cells[index].X, cells[index].Y);
            Assert.Equal(FarmingActionStatus.Success, result.Status);
            Assert.NotNull(result.ItemId);
        }

        Assert.Equal(12, session.Inventory.Count(FarmingItemIds.CropAProduce));
        Assert.Equal(12, session.Inventory.Count(FarmingItemIds.CropBProduce));
        for (int index = 0; index < cells.Count; index++)
        {
            FarmTileState tile = session.State.GetTile(AreaId, cells[index].X, cells[index].Y);
            Assert.True(tile.IsTilled);
            if (index < CropACells)
            {
                Assert.Null(tile.Crop);
            }
            else
            {
                Assert.True(tile.Crop!.IsRegrowing);
                Assert.Equal(2, tile.Crop.RegrowDaysRemaining);
            }
        }

        ui.RefreshInventory(session.Inventory, items);
        Assert.Contains(ui.HotbarEntries, entry =>
            entry.ItemId == FarmingItemIds.CropAProduce && entry.Quantity == "12");
        Assert.Contains(ui.HotbarEntries, entry =>
            entry.ItemId == FarmingItemIds.CropBProduce && entry.Quantity == "12");

        // Regrowth: uma única rega seguida de um salto de dois dias conta só um passo.
        WaterCells(session, cells, start: CropACells);
        session.AdvanceToDay(session.LastProcessedDay + 2);
        foreach ((int x, int y) in cells.Skip(CropACells))
        {
            CropState crop = session.State.GetTile(AreaId, x, y).Crop!;
            Assert.True(crop.IsRegrowing);
            Assert.Equal(1, crop.RegrowDaysRemaining);
        }

        WaterCells(session, cells, start: CropACells);
        session.AdvanceToDay(session.LastProcessedDay + 1);
        foreach ((int x, int y) in cells.Skip(CropACells))
            Assert.True(session.State.GetTile(AreaId, x, y).IsMature(crops));

        for (int index = CropACells; index < cells.Count; index++)
        {
            Assert.Equal(FarmingActionStatus.Success,
                session.Harvest(AreaId, cells[index].X, cells[index].Y).Status);
        }
        Assert.Equal(24, session.Inventory.Count(FarmingItemIds.CropBProduce));
        ui.RefreshInventory(session.Inventory, items);
        Assert.Contains(ui.HotbarEntries, entry =>
            entry.ItemId == FarmingItemIds.CropBProduce && entry.Quantity == "24");

        var saveWatch = Stopwatch.StartNew();
        FarmingStateSaveData data = session.State.CaptureState();
        FarmingSession restored = FarmingSession.RestoreForWorldDay(data, items, crops, farmland, messages,
            currentDay: session.LastProcessedDay);
        saveWatch.Stop();
        _output.WriteLine($"Captura e restauração de {CellCount} células: {saveWatch.Elapsed.TotalMilliseconds:F2} ms.");
        Assert.True(saveWatch.Elapsed < TimeSpan.FromSeconds(5),
            $"O round-trip de {CellCount} células excedeu a guarda de 5 s.");

        Assert.Equal(session.LastProcessedDay, restored.LastProcessedDay);
        Assert.Equal(12, restored.Inventory.Count(FarmingItemIds.CropAProduce));
        Assert.Equal(24, restored.Inventory.Count(FarmingItemIds.CropBProduce));
        Assert.Equal(CellCount, restored.State.Count);
        foreach ((int x, int y) in cells.Skip(CropACells))
            Assert.True(restored.State.GetTile(AreaId, x, y).Crop!.IsRegrowing);
    }

    private static void WaterAll(FarmingSession session, List<(int X, int Y)> cells) =>
        WaterCells(session, cells, start: 0);

    private static void WaterCells(FarmingSession session, List<(int X, int Y)> cells, int start)
    {
        for (int index = start; index < cells.Count; index++)
        {
            Assert.Equal(FarmingActionStatus.Success,
                session.UseTool(AreaId, cells[index].X, cells[index].Y, FarmingItemIds.WateringCan).Status);
        }
    }
}
