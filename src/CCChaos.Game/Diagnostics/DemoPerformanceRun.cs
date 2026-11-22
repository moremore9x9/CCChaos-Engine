using System.Diagnostics;
using System.Text.Json;
using CCChaos.Engine.Input;
using Microsoft.Xna.Framework;

namespace CCChaos.Game;

// Prova da demo, não uma fonte de input de gameplay. As janelas estáveis excluem eventos e aquecimento.
internal sealed class DemoPerformanceRun : IInputSource<DemoAction>
{
    /// <summary>
    /// Área inicial explícita do roteiro. O mapa inicial de jogo novo pode mudar sem
    /// deslocar as amostras de diálogo, colisão e câmera para outro cenário.
    /// </summary>
    public const string StartingAreaId = "courtyard";

    private readonly Samples[] _samples;
    private long _tick = -1;
    private ulong _held;
    private long _lastDraw;
    private Vector2 _previousPlayer;
    private bool _hasPreviousPlayer;
    private int _inactiveUpdates;
    private readonly int[] _initialCollections = [GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2)];

    public int FrameLimit { get; }
    private int Tick => (int)_tick;
    private int SampleIndex => Tick switch
    {
        >= 140 and <= 230 => 0,
        >= 270 and <= 350 or >= 390 and <= 470 => 1,
        >= 560 and <= 600 => 2,
        >= 750 and <= 830 => 3,
        _ => -1,
    };

    public DemoPerformanceRun(int frameLimit)
    {
        if (frameLimit is < 1800 or > 36000) throw new ArgumentOutOfRangeException(nameof(frameLimit));
        FrameLimit = frameLimit;
        _samples = [new("dialogue", frameLimit), new("walking", frameLimit), new("collision", frameLimit), new("camera", frameLimit)];
    }

    public void Poll()
    {
        _tick++;
        DemoAction? action = Tick switch
        {
            >= 60 and <= 80 => DemoAction.MoveRight,
            120 => DemoAction.CheckAction,
            240 => DemoAction.CancelDialogue,
            >= 246 and <= 365 => DemoAction.MoveDown,
            >= 366 and <= 605 => DemoAction.MoveLeft,
            >= 606 and <= 724 => DemoAction.MoveRight,
            726 or 847 => DemoAction.ToggleCamera,
            >= 727 and <= 846 => DemoAction.MoveRight,
            >= 848 and <= 967 => DemoAction.MoveDown,
            >= 968 and <= 1087 => DemoAction.MoveUp,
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
        int index = SampleIndex;
        if (index >= 0)
        {
            if (index == 0 && !dialogueOpen || index == 3 && !scene.FreeCamera)
                throw new InvalidOperationException($"O roteiro do perfil não atingiu diálogo/câmera livre (amostra {index}).");
            if (_hasPreviousPlayer && index == 2 && scene.PlayerPosition != _previousPlayer)
                throw new InvalidOperationException($"O roteiro do perfil não manteve contato com a parede (amostra {index}).");
            if (_hasPreviousPlayer && index == 1 && scene.PlayerPosition == _previousPlayer)
                throw new InvalidOperationException($"O roteiro do perfil não produziu movimento livre (amostra {index}).");
            Samples sample = _samples[index];
            sample.Updates++;
            sample.UpdateTicks += duration.Ticks;
            sample.MaximumUpdateTicks = Math.Max(sample.MaximumUpdateTicks, duration.Ticks);
            sample.UpdateAllocatedBytes += allocatedBytes;
            if (!active) _inactiveUpdates++;
        }
        _previousPlayer = scene.PlayerPosition;
        _hasPreviousPlayer = true;
    }

    public void RecordDraw(TimeSpan duration, long allocatedBytes, long timestamp)
    {
        int index = SampleIndex;
        if (index >= 0 && _lastDraw != 0)
        {
            Samples sample = _samples[index];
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
        int gen0 = GC.CollectionCount(0) - _initialCollections[0];
        int gen1 = GC.CollectionCount(1) - _initialCollections[1];
        int gen2 = GC.CollectionCount(2) - _initialCollections[2];
        long managedBytes = GC.GetTotalMemory(forceFullCollection: false);
        long workingSetBytes = Environment.WorkingSet;
        foreach (Samples sample in _samples)
        {
            if (sample.Draws == 0 || sample.Updates == 0) throw new InvalidOperationException("Perfil sem amostras de todos os cenários.");
            Array.Sort(sample.FrameMilliseconds, 0, sample.Draws);
            double totalMilliseconds = 0;
            for (int i = 0; i < sample.Draws; i++) totalMilliseconds += sample.FrameMilliseconds[i];
            Console.WriteLine("PROFILE " + JsonSerializer.Serialize(new
            {
                scenario = sample.Name,
                updates = sample.Updates,
                draws = sample.Draws,
                fps = sample.Draws * 1000 / totalMilliseconds,
                ups = sample.Updates * 1000 / totalMilliseconds,
                frameMeanMs = totalMilliseconds / sample.Draws,
                frameP95Ms = sample.FrameMilliseconds[(int)Math.Ceiling(sample.Draws * 0.95) - 1],
                frameMaxMs = sample.FrameMilliseconds[sample.Draws - 1],
                updateMeanMs = TimeSpan.FromTicks(sample.UpdateTicks).TotalMilliseconds / sample.Updates,
                updateMaxMs = TimeSpan.FromTicks(sample.MaximumUpdateTicks).TotalMilliseconds,
                drawMeanMs = TimeSpan.FromTicks(sample.DrawTicks).TotalMilliseconds / sample.Draws,
                drawMaxMs = TimeSpan.FromTicks(sample.MaximumDrawTicks).TotalMilliseconds,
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
        public long UpdateTicks;
        public long DrawTicks;
        public long MaximumUpdateTicks;
        public long MaximumDrawTicks;
        public long UpdateAllocatedBytes;
        public long DrawAllocatedBytes;
    }
}
