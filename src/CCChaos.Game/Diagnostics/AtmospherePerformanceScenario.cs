using System.Text.Json;
using CCChaos.Game.Calendar;
using CCChaos.Game.Resources;
using Microsoft.Xna.Framework;

namespace CCChaos.Game;

/// <summary>Roteiro de produção na Fazenda a partir de fixture de data, clima e posição.</summary>
internal sealed class AtmospherePerformanceScenario
{
    private enum Step { Start, Axe, WalkSouth, WalkEast, Hoe, Save, Switch, Reload, Done }
    private Step _step;
    private DemoScene? _scene;
    private int _neutral;
    private int _ticks;
    private bool _held;
    private int _falls;
    private int _farming;
    private int _switches;
    private bool _restored;
    private int _peak;
    private long _dropped;

    public ValleyWeather Fixture { get; }
    public int SampleIndex { get; private set; } = -1;
    public static Vector2 StartingPosition => new(48, 240);

    public AtmospherePerformanceScenario(int season)
    {
        WeatherKind target = season switch { 0 => WeatherKind.Rain, 1 => WeatherKind.Storm, 2 => WeatherKind.Wind, _ => WeatherKind.Snow };
        uint seed = 0x42A36D1;
        long day = season switch { 0 => 2, 1 => 40, _ => season * 28 + 1 };
        while (ValleyWeather.Forecast(seed, day) != target) seed++;
        Fixture = ValleyWeather.Create(seed, day);
    }

    public ulong NextActions()
    {
        _ticks++;
        if (_scene is null || _ticks < 120 || _neutral > 0)
        {
            if (_neutral > 0) _neutral--;
            return 0;
        }
        switch (_step)
        {
            case Step.Start:
                _step = Step.Axe;
                return Mask(DemoAction.HotbarSlot3) | Mask(DemoAction.MoveLeft);
            case Step.Axe:
                if (_scene.TreeFalls > 0) { _step = Step.WalkSouth; _neutral = 40; return 0; }
                _held = !_held;
                return _held ? Mask(DemoAction.UseTool) : 0;
            case Step.WalkSouth:
                if (_scene.PlayerPosition.Y < 384) return Mask(DemoAction.MoveDown);
                _step = Step.WalkEast;
                return Mask(DemoAction.MoveRight);
            case Step.WalkEast:
                if (_scene.PlayerPosition.X < 128) return Mask(DemoAction.MoveRight);
                _step = Step.Hoe;
                return Mask(DemoAction.HotbarSlot1);
            case Step.Hoe:
                _step = Step.Save;
                _neutral = 45;
                return Mask(DemoAction.UseTool);
            case Step.Save:
                _step = Step.Switch;
                return Mask(DemoAction.SaveGame);
            case Step.Switch:
                _step = Step.Reload;
                _neutral = 12;
                return Mask(DemoAction.SwitchScene);
            case Step.Reload:
                _step = Step.Done;
                return Mask(DemoAction.LoadGame);
            default:
                return 0;
        }
    }

    public void Observe(DemoScene scene, ulong actions)
    {
        bool changed = _scene is not null && !ReferenceEquals(scene, _scene);
        bool transition = changed || (actions & (Mask(DemoAction.SaveGame) | Mask(DemoAction.LoadGame)
            | Mask(DemoAction.SwitchScene))) != 0;
        SampleIndex = transition ? 2 : _ticks < 110 || scene.AreaId != "farm" ? -1
            : _step is Step.Axe or Step.WalkSouth or Step.WalkEast or Step.Hoe or Step.Save ? 1 : 0;
        _peak = Math.Max(_peak, scene.PeakParticles);
        if (changed)
        {
            _switches++;
            _dropped += _scene!.DroppedParticles;
            _falls += _scene.TreeFalls;
            _farming += _scene.FarmingEffects;
            if (_step == Step.Done)
                _restored = scene.AreaId == "farm" && scene.OutdoorWeather == Fixture.Today
                    && scene.ResourceStageOf("farm.tree.west_a") == ResourceStage.Stump
                    && scene.IsSoilTilled(9, 24)
                    && scene.IsSoilWet(9, 24) == Fixture.IsRainy;
        }
        _scene = scene;
    }

    public void Report()
    {
        Console.WriteLine("PROFILE " + JsonSerializer.Serialize(new
        {
            scenario = "farmAtmosphere", step = _step.ToString(), weather = Fixture.Today.ToString(),
            fixtureDay = Fixture.Day, hour = 22, falls = _falls, farming = _farming,
            transitions = _switches, restored = _restored, peakParticles = _peak,
            droppedParticles = _dropped + (_scene?.DroppedParticles ?? 0), player = _scene?.PlayerPosition.ToString(),
        }));
        if (_falls != 1 || _farming != 1 || _switches != 2 || !_restored || _peak <= 0)
            throw new InvalidOperationException("O roteiro atmosférico não confirmou queda, agricultura e restauração.");
    }

    private static ulong Mask(DemoAction action) => 1UL << (int)action;
}
