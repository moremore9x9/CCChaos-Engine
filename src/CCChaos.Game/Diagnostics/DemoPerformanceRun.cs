using System.Diagnostics;
using System.Text.Json;
using CCChaos.Engine.Input;
using CCChaos.Engine.Persistence;
using Microsoft.Xna.Framework;

namespace CCChaos.Game;

// Prova da demo, não uma fonte de input de gameplay. As janelas estáveis excluem eventos e aquecimento.
internal sealed class DemoPerformanceRun : IInputSource<DemoAction>
{
    /// <summary>
    /// Área inicial explícita do roteiro. O mapa inicial de jogo novo pode mudar sem
    /// deslocar as amostras de diálogo, colisão e câmera para outro cenário.
    /// </summary>
    public const string StartingAreaId = "farm";

    private readonly Samples[] _samples;
    private readonly StageSample[] _stages = new StageSample[(int)Stage.Count];
    private long _saveBytes;

    internal enum Stage
    {
        Calendar, Capture, Validate, Read, Restore, SceneConstruction, SceneActivation,
        ScenePublication, Serialize, Flush, PublishFile, Count
    }

    private struct StageSample
    {
        public int Count;
        public long ElapsedTicks;
        public long MaximumTicks;
        public long AllocatedBytes;
    }

    internal readonly struct Measurement(DemoPerformanceRun? run, Stage stage) : IDisposable
    {
        private readonly long _started = run is null ? 0 : Stopwatch.GetTimestamp();
        private readonly long _allocated = run is null ? 0 : GC.GetAllocatedBytesForCurrentThread();

        public void Dispose()
        {
            if (run is not null) run.AddStage(stage, Stopwatch.GetElapsedTime(_started),
                GC.GetAllocatedBytesForCurrentThread() - _allocated);
        }
    }

    private void AddStage(Stage stage, TimeSpan elapsed, long allocatedBytes = 0)
    {
        ref StageSample sample = ref _stages[(int)stage];
        sample.Count++;
        sample.ElapsedTicks += elapsed.Ticks;
        sample.MaximumTicks = Math.Max(sample.MaximumTicks, elapsed.Ticks);
        sample.AllocatedBytes += allocatedBytes;
    }

    public void RecordWrite(SaveWriteMetrics metrics)
    {
        _saveBytes = Math.Max(_saveBytes, metrics.Bytes);
        if (metrics.Serialize != TimeSpan.Zero) AddStage(Stage.Serialize, metrics.Serialize);
        if (metrics.Flush != TimeSpan.Zero) AddStage(Stage.Flush, metrics.Flush);
        if (metrics.Publish != TimeSpan.Zero) AddStage(Stage.PublishFile, metrics.Publish);
    }

    private readonly ArenaPerformanceScenario? _arena;
    public AtmospherePerformanceScenario? Atmosphere { get; }
    private long _tick = -1;
    private ulong _held;
    private long _lastDraw;
    private Vector2 _previousPlayer;
    private bool _hasPreviousPlayer;
    private int _inactiveUpdates;
    private readonly int[] _initialCollections = [GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2)];

    public int FrameLimit { get; }
    private int Tick => (int)_tick;
    public bool UsesArena => _arena is not null;
    public string AreaId => UsesArena ? Combat.ArenaVisit.EncounterAreaId : Atmosphere is not null ? "farm" : StartingAreaId;
    private int SampleIndex => _arena?.SampleIndex ?? Atmosphere?.SampleIndex ?? (Tick switch
    {
        >= 100 and <= 200 => 0,
        >= 300 and <= 500 => 1,
        >= 600 and <= 800 => 2,
        >= 900 and <= 1000 => 3,
        _ => -1,
    });

    public DemoPerformanceRun(int frameLimit, bool arena = false, int? atmosphereSeason = null)
    {
        if (frameLimit is < 1800 or > 36000) throw new ArgumentOutOfRangeException(nameof(frameLimit));
        FrameLimit = frameLimit;
        if (arena) _arena = new ArenaPerformanceScenario();
        if (atmosphereSeason is int season) Atmosphere = new AtmospherePerformanceScenario(season);
        _samples = arena
            ? [new("arenaStable", frameLimit), new("arenaCombat", frameLimit), new("arenaLoadAndTransitions", frameLimit)]
            : Atmosphere is not null
            ? [new("farmStable", frameLimit), new("farmActions", frameLimit), new("farmLoadAndTransitions", frameLimit)]
            : [new("farmStable", frameLimit), new("farmWalking", frameLimit), new("farmCamera", frameLimit), new("farmIdle", frameLimit)];
    }

    public void Poll()
    {
        _tick++;
        if (_arena is not null)
        {
            _held = _arena.NextActions();
            return;
        }
        if (Atmosphere is not null)
        {
            _held = Atmosphere.NextActions();
            return;
        }
        DemoAction? action = Tick switch
        {
            550 => DemoAction.ToggleCamera,
            >= 300 and <= 400 => DemoAction.MoveRight,
            >= 420 and <= 500 => DemoAction.MoveLeft,
            _ => null,
        };
        _held = action.HasValue ? 1UL << (int)action.Value : 0;
    }

    public bool IsDown(DemoAction action) => (_held & (1UL << (int)action)) != 0;

    public void RecordUpdate(TimeSpan duration, long allocatedBytes, DemoScene scene, bool dialogueOpen, bool active,
        SceneResourceCounts resources)
    {
        if (resources.ActiveScenes != 1 || resources.Textures != 1 || resources.Entities != scene.EntityCount)
            throw new InvalidOperationException("Recursos ativos inconsistentes durante o perfil.");
        _arena?.Observe(scene, _held);
        Atmosphere?.Observe(scene, _held);
        int index = SampleIndex;
        if (index >= 0)
        {
            if (!UsesArena && Atmosphere is null && index == 2 && !scene.FreeCamera)
                throw new InvalidOperationException($"O roteiro do perfil não atingiu a câmera livre (amostra {index}).");
            if (!UsesArena && Atmosphere is null && _hasPreviousPlayer && index == 3 && scene.PlayerPosition != _previousPlayer)
                throw new InvalidOperationException($"O perfil não manteve a pausa de ações (amostra {index}).");
            Samples sample = _samples[index];
            if (!UsesArena && Atmosphere is null && index == 1 && _hasPreviousPlayer
                && scene.PlayerPosition != _previousPlayer)
                sample.Moved = true;
            if (!UsesArena && Atmosphere is null && index == 1 && Tick == 500 && !sample.Moved)
                throw new InvalidOperationException($"O perfil não produziu movimento livre, área {scene.AreaId}, posição {scene.PlayerPosition}.");
            sample.Updates++;
            sample.ParticlePeak = Math.Max(sample.ParticlePeak, scene.ActiveParticles);
            sample.Particles = scene.ActiveParticles;
            sample.DroppedParticles = Math.Max(sample.DroppedParticles, scene.DroppedParticles);
            sample.UpdateTicks += duration.Ticks;
            sample.MaximumUpdateTicks = Math.Max(sample.MaximumUpdateTicks, duration.Ticks);
            sample.UpdateAllocatedBytes += allocatedBytes;
            if (!active) _inactiveUpdates++;
        }
        _previousPlayer = scene.PlayerPosition;
        _hasPreviousPlayer = true;
    }

    public void RecordDraw(TimeSpan duration, long allocatedBytes, long timestamp, int visibleLights = 0)
    {
        int index = SampleIndex;
        if (index >= 0 && _lastDraw != 0)
        {
            Samples sample = _samples[index];
            sample.PeakVisibleLights = Math.Max(sample.PeakVisibleLights, visibleLights);
            sample.FrameMilliseconds[sample.Draws++] = Stopwatch.GetElapsedTime(_lastDraw, timestamp).TotalMilliseconds;
            sample.DrawTicks += duration.Ticks;
            sample.MaximumDrawTicks = Math.Max(sample.MaximumDrawTicks, duration.Ticks);
            sample.DrawAllocatedBytes += allocatedBytes;
        }
        _lastDraw = timestamp;
    }

    // Executado depois de Game.Dispose; ordenar/serializar e coletar memória não contamina as amostras.
    public void Report()
    {
        _arena?.Report();
        for (int index = 0; index < _stages.Length; index++)
        {
            StageSample sample = _stages[index];
            if (sample.Count == 0) continue;
            Stage stage = (Stage)index;
            Console.WriteLine("PROFILE_STAGE " + JsonSerializer.Serialize(new
            {
                area = AreaId,
                stage = stage.ToString(),
                calls = sample.Count,
                totalMs = TimeSpan.FromTicks(sample.ElapsedTicks).TotalMilliseconds,
                maxMs = TimeSpan.FromTicks(sample.MaximumTicks).TotalMilliseconds,
                allocatedBytes = stage is Stage.Serialize or Stage.Flush or Stage.PublishFile
                    ? (long?)null : sample.AllocatedBytes,
                maxSaveBytes = stage == Stage.Serialize ? (long?)_saveBytes : null,
            }));
        }
        Atmosphere?.Report();
        if (Atmosphere is not null && _samples[0].PeakVisibleLights == 0)
            throw new InvalidOperationException("O perfil da Fazenda não desenhou luz local na janela estável.");
        int gen0 = GC.CollectionCount(0) - _initialCollections[0];
        int gen1 = GC.CollectionCount(1) - _initialCollections[1];
        int gen2 = GC.CollectionCount(2) - _initialCollections[2];
        long managedBytes = GC.GetTotalMemory(forceFullCollection: false);
        long workingSetBytes = Environment.WorkingSet;
        foreach (Samples sample in _samples)
        {
            if (sample.Updates == 0 || (sample.Draws == 0 && !UsesArena && Atmosphere is null))
                throw new InvalidOperationException("Perfil sem amostras de todos os cenários.");
            Array.Sort(sample.FrameMilliseconds, 0, sample.Draws);
            double totalMilliseconds = 0;
            for (int i = 0; i < sample.Draws; i++) totalMilliseconds += sample.FrameMilliseconds[i];
            double? fps = sample.Draws > 0 ? sample.Draws * 1000 / totalMilliseconds : null;
            Console.WriteLine("PROFILE " + JsonSerializer.Serialize(new
            {
                area = AreaId,
                scenario = sample.Name,
                updates = sample.Updates,
                draws = sample.Draws,
                fps,
                ups = totalMilliseconds > 0 ? (double?)(sample.Updates * 1000 / totalMilliseconds) : null,
                frameMeanMs = sample.Draws > 0 ? (double?)(totalMilliseconds / sample.Draws) : null,
                frameMedianMs = sample.Draws > 0 ? (double?)sample.FrameMilliseconds[(sample.Draws - 1) / 2] : null,
                frameP95Ms = sample.Draws > 0 ? (double?)sample.FrameMilliseconds[(int)Math.Ceiling(sample.Draws * 0.95) - 1] : null,
                frameMaxMs = sample.Draws > 0 ? (double?)sample.FrameMilliseconds[sample.Draws - 1] : null,
                updateMeanMs = TimeSpan.FromTicks(sample.UpdateTicks).TotalMilliseconds / sample.Updates,
                updateMaxMs = TimeSpan.FromTicks(sample.MaximumUpdateTicks).TotalMilliseconds,
                drawMeanMs = sample.Draws > 0 ? (double?)(TimeSpan.FromTicks(sample.DrawTicks).TotalMilliseconds / sample.Draws) : null,
                drawMaxMs = TimeSpan.FromTicks(sample.MaximumDrawTicks).TotalMilliseconds,
                visibleLightsPeak = sample.PeakVisibleLights,
                particles = sample.Particles,
                particlePeak = sample.ParticlePeak,
                droppedParticles = sample.DroppedParticles,
                updateAllocatedBytes = sample.UpdateAllocatedBytes,
                drawAllocatedBytes = sample.DrawAllocatedBytes,
            }));
        }
        Console.WriteLine("PROFILE " + JsonSerializer.Serialize(new
        {
            inactiveUpdates = _inactiveUpdates,
            gen0,
            gen1,
            gen2,
            managedBytes,
            workingSetBytes,
        }));
    }

    private sealed class Samples(string name, int capacity)
    {
        public string Name { get; } = name;
        public double[] FrameMilliseconds { get; } = new double[capacity];
        public int Updates;
        public int Draws;
        public bool Moved;
        public int ParticlePeak;
        public int PeakVisibleLights;
        public int Particles;
        public long DroppedParticles;
        public long UpdateTicks;
        public long DrawTicks;
        public long MaximumUpdateTicks;
        public long MaximumDrawTicks;
        public long UpdateAllocatedBytes;
        public long DrawAllocatedBytes;
    }
}
