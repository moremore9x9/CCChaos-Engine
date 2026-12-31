using CCChaos.Engine.Entities;
using CCChaos.Engine.Maps;
using CCChaos.Engine.Simulation;
using CCChaos.Engine.World;
using CCChaos.Game;
using CCChaos.Game.Calendar;
using CCChaos.Game.Farming;
using CCChaos.Game.Resources;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>Mundo real headless para exercitar a transação de dia sem GraphicsDevice.</summary>
internal sealed class DayTransitionTestWorld
{
    public MapAssets.Definition[] Maps { get; }
    public Func<string, PropAssets.PropDefinition> GetProp { get; }
    public ResourceCatalog Catalog { get; }
    public ResourceSession Resources { get; }
    public FarmingSession Farming { get; }
    public WorldState World { get; } = new();
    public DemoAudioSettings Audio { get; } = new()
    {
        MusicVolume = 0.25f,
        EffectsVolume = 0.5f,
        Muted = false,
    };
    public SimulationClock Clock { get; } =
        new(DemoSaveData.SimulationRateNumerator, DemoSaveData.SimulationRateDenominator);
    public FarmlandCatalog Farmland { get; }

    public DayTransitionTestWorld()
    {
        string root = FarmingTestData.ProductionContentRoot();
        string productionRoot = FarmingTestData.ProductionContentRoot();
        PropAssets.Definition propDoc;
        using (FileStream stream = File.OpenRead(Path.Combine(productionRoot, "Content", "Data", "props.json")))
            propDoc = PropAssets.ReadDocument(stream);
        Dictionary<string, PropAssets.PropDefinition> props =
            PropAssets.BuildDefinitions(propDoc, textureSize: null);
        GetProp = id => props[id];
        Maps =
        [
            Load(root, "Farm.tmj", GetProp),
            Load(productionRoot, "Farmhouse.tmj", GetProp),
            Load(productionRoot, "Greenhouse.tmj", GetProp),
            Load(productionRoot, "EcologyMeadow.tmj", GetProp),
            Load(productionRoot, "EcologyGrove.tmj", GetProp),
            Load(productionRoot, "EcologyNursery.tmj", GetProp),
            Load(productionRoot, "EcologyShaded.tmj", GetProp),
            Load(productionRoot, "EcologyBramble.tmj", GetProp),
            Load(productionRoot, "EcologyBeach.tmj", GetProp),
            Load(productionRoot, "EcologyAmberGlade.tmj", GetProp),
        ];
        Catalog = ResourceGameplayHarness.LoadCatalog();
        Resources = ResourceSession.CreateStarting(Catalog);
        Farming = FarmingSession.CreateStarting(FarmingTestData.Items(), FarmingTestData.Crops(),
            FarmingTestData.Farmland(), FarmingTestData.Messages(), lastProcessedDay: 2);
        Farmland = FarmingTestData.Farmland();
    }

    public void PrepareDirtyLiveState()
    {
        Assert.True(Farming.UseTool("farm", 12, 20, FarmingItemIds.Hoe).Status
            == FarmingActionStatus.Success);
        Assert.True(Farming.UseTool("farm", 12, 20, FarmingItemIds.WateringCan).Status
            == FarmingActionStatus.Success);
        Assert.True(Farming.Plant("farm", 12, 20, FarmingItemIds.CropASeed).Status
            == FarmingActionStatus.Success);
        Assert.Equal(17, Farming.Inventory.Add(FarmingItemIds.Wood, 17, Farming.Items));
        Assert.Equal(3, Farming.Inventory.Add(FarmingItemIds.Stone, 3, Farming.Items));
        for (int hit = 0; hit < 10; hit++)
            Assert.True(Resources.ApplyHit("farm.tree.west_b", FarmingItemIds.Axe,
                _ => true).Result is ResourceHitResult.Damaged or ResourceHitResult.BecameStump);
        Assert.True(Resources.ApplyHit("farm.rock.west", FarmingItemIds.Pickaxe,
            _ => true).Result == ResourceHitResult.Removed);
    }

    public DemoSaveData CaptureBaseline(SimulationClockState time) =>
        DemoSaveData.Capture("farmhouse", new EntityState("player",
                Maps[1].GetSpawn(MapAssets.WakeSpawnName).X, Maps[1].GetSpawn(MapAssets.WakeSpawnName).Y),
            [], Audio, new WorldState(), time, Farming.State.CaptureState(),
            ResourceSession.CreateStarting(Catalog).CaptureState(), DemoSaveData.CurrentCalendarVersion);

    public DayTransitionContext Context(SimulationClockState time) => new(Farming, Resources, World,
        time, Audio, new Vector2(16, 16), Maps, GetProp, Clock, Farmland);

    private static MapAssets.Definition Load(string root, string name,
        Func<string, PropAssets.PropDefinition> getProp)
    {
        TileMap map = TiledMapReader.Load(Path.Combine(root, "Content", "Maps", name));
        return MapAssets.Definition.Read(map, $"Content/Maps/{name}", 16, new Vector2(16, 16), getProp);
    }
}
