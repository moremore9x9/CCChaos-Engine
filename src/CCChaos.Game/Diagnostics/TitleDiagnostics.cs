using System.Diagnostics;
using System.Text.Json;
using CCChaos.Engine.Persistence;
using CCChaos.Engine.Rendering;
using Microsoft.Xna.Framework.Input;

namespace CCChaos.Game;

/// <summary>Roteiro opt-in sobre os controles do título, os slots e as cenas reais.</summary>
internal sealed class TitleDiagnostics
{
    private const string First = "João";
    private const string Second = "Lúcia";
    private readonly int? _profileFrames;
    private readonly int? _targetCycles;
    private readonly bool _reopen;
    private readonly bool _advanceFixture;
    public PlayerMenuDiagnostics? PlayerMenu { get; }
    private bool _firstSlept;
    private readonly string? _captureDirectory;
    private readonly LocalProfiles _catalog;
    private readonly Dictionary<string, byte[]> _snapshots = new(StringComparer.Ordinal);
    private readonly HashSet<string> _captures = new(StringComparer.Ordinal);
    private readonly List<double> _stableIntervals = new(1800);
    private readonly List<double> _actionIntervals = new(512);
    private readonly Queue<Action<TitleScreen>> _tour = new();
    private long _lastDraw;
    private long _stableUpdateBytes;
    private long _stableDrawBytes;
    private long _otherUpdateBytes;
    private long _otherDrawBytes;
    private int _titleDraws;
    private int _inactiveUpdates;
    private int _activeUpdates;
    private int _stableUpdates;
    private int _stableInactiveUpdates;
    private int _stableDraws;
    private int _phase;
    private int _cycles;
    private int _returns;
    private int _entries;
    private int _resizes;
    private long _minHeap = long.MaxValue;
    private long _maxHeap;
    private bool _inside;
    private bool _completed;
    private bool _disposed;
    private int _titleChannels;
    private int _gameChannels;
    private int _quitStep;
    private int _arenaUpdates;
    private bool _arenaDamageObserved;

    public TitleDiagnostics(int? profileFrames, int? targetCycles, string root, string? captureDirectory, bool reopen, bool advanceFixture = false, bool playerMenuTour = false)
    {
        _profileFrames = profileFrames;
        _targetCycles = targetCycles;
        _reopen = reopen;
        _advanceFixture = advanceFixture;
        if (playerMenuTour) PlayerMenu = new PlayerMenuDiagnostics(captureDirectory);
        _catalog = new LocalProfiles(root, explicitSlot: false);
        _captureDirectory = captureDirectory;
        if (captureDirectory is not null) Directory.CreateDirectory(captureDirectory);
        if (reopen)
        {
            foreach (LocalProfiles.Summary entry in _catalog.List())
            {
                if (entry.Profile?.Name is not (First or Second)) throw new InvalidDataException("Raiz de roteiro inválida.");
                _snapshots.Add(entry.Profile.Name, File.ReadAllBytes(_catalog.Open(entry.Slot).FilePath));
                if (entry.Profile.Name == First) _firstSlept = entry.Date is { Year: 1, SeasonIndex: 0, Day: 2 };
            }
            if (_snapshots.Count != 2) throw new InvalidDataException("São esperadas duas partidas do roteiro.");
            CheckSaves();
            if (_advanceFixture && _firstSlept) throw new InvalidDataException("O roteiro já publicou o dia seguinte.");
            return;
        }
        Add(TitleAction.Load);
        Add(TitleAction.Back);
        Add(TitleAction.Language);
        Add(TitleAction.English);
        Add(TitleAction.Back);
        Add(TitleAction.Credits);
        Add(TitleAction.Next);
        Add(TitleAction.Back);
        Add(TitleAction.New);
        Add(TitleAction.Start);
        Add(TitleAction.Advanced);
        Add(TitleAction.Back);
        Add(TitleAction.FarmTypes);
        Add(TitleAction.Back);
        FinishForm(First, "Vale do Ipê", false);

        void Add(TitleAction action) => _tour.Enqueue(title => title.Exercise(action));
    }

    private bool Stable => _profileFrames.HasValue && _phase == 0 && _titleDraws >= 120;
    public void RecordUpdate(long bytes, bool active)
    {
        if (active) _activeUpdates++;
        else _inactiveUpdates++;
        if (Stable)
        {
            _stableUpdates++;
            _stableUpdateBytes += bytes;
            if (!active) _stableInactiveUpdates++;
        }
        else if (_phase is >= 1 and <= 5) _otherUpdateBytes += bytes;
    }

    public void RecordDraw(long bytes)
    {
        long now = Stopwatch.GetTimestamp();
        bool stable = Stable;
        if (_lastDraw != 0)
        {
            if (stable) _stableIntervals.Add(Stopwatch.GetElapsedTime(_lastDraw, now).TotalMilliseconds);
            else if (_phase is >= 1 and <= 5) _actionIntervals.Add(Stopwatch.GetElapsedTime(_lastDraw, now).TotalMilliseconds);
        }
        _titleDraws++;
        if (stable) { _stableDraws++; _stableDrawBytes += bytes; }
        else if (_phase is >= 1 and <= 5) _otherDrawBytes += bytes;
        _lastDraw = now;
    }

    public void ExerciseTitle(DemoGame game, TitleScreen title)
    {
        if (game.HasTitleTestWorld) throw new InvalidOperationException("O título conserva uma sessão.");
        if (_phase == 0)
        {
            int trigger = _profileFrames.HasValue ? Math.Max(900, _profileFrames.Value - 270) : 2;
            if (_titleDraws < trigger) return;
            if (_reopen && title.Text.Language != "en") throw new InvalidOperationException("Idioma não restaurado no boot.");
            _phase = _reopen ? 4 : 1;
        }
        if (_phase == 7)
        {
            if (_titleDraws >= (_profileFrames ?? 8) - 6 && _titleDraws != _lastActionFrame)
            {
                _lastActionFrame = _titleDraws;
                switch (_quitStep++)
                {
                    case 0: title.Exercise(TitleAction.Quit); break;
                    case 1: title.Exercise(TitleAction.Back); break;
                    case 2: title.Exercise(TitleAction.Quit); break;
                    default:
                        if (_titleDraws >= (_profileFrames ?? 0))
                        {
                            _completed = true;
                            title.Exercise(TitleAction.Yes);
                        }
                        break;
                }
            }
            return;
        }

        if (title.Page == TitlePage.Loading || _titleDraws % 2 != 0 || _lastActionFrame == _titleDraws) return;
        _lastActionFrame = _titleDraws;
        if (_tour.TryDequeue(out Action<TitleScreen>? action))
        {
            action(title);
            return;
        }
        if (_inside) throw new InvalidOperationException("Estado de roteiro incompatível.");
        if (_phase == 2)
        {
            _phase = 3;
            game.ChangeTitleTestLayout(150, -157);
            _resizes++;
            title.Exercise(TitleAction.Load);
            _tour.Enqueue(screen => screen.ExerciseProfile(First, TitleAction.ArchiveSlot));
            _tour.Enqueue(screen => screen.Exercise(TitleAction.Back));
            _tour.Enqueue(screen => screen.Exercise(TitleAction.Back));
            _tour.Enqueue(screen => screen.Exercise(TitleAction.New));
            FinishForm(Second, "Sol da Serra", true);
        }
        else if (_phase >= 4)
        {
            if (_phase == 4) _phase = 5;
            if (_targetCycles.HasValue && _cycles > 0 && _cycles <= 96 && _cycles % 12 == 0)
            {
                game.ChangeTitleTestLayout(_resizes % 2 == 0 ? 150 : 75, _resizes % 2 == 0 ? -157 : 0);
                _resizes++;
            }
            title.Exercise(TitleAction.Load);
            string profile = _cycles % 2 == 0 ? First : Second;
            _tour.Enqueue(screen => screen.ExerciseProfile(profile, TitleAction.OpenSlot));
        }
    }

    private int _lastActionFrame = -1;

    private void FinishForm(string name, string farm, bool alterAppearance)
    {
        _tour.Enqueue(title => title.Exercise(TitleAction.Name));
        _tour.Enqueue(title => title.ExerciseText(name));
        _tour.Enqueue(title => title.Exercise(TitleAction.Farm));
        _tour.Enqueue(title => title.ExerciseText(farm));
        _tour.Enqueue(title => title.Exercise(TitleAction.Favorite));
        _tour.Enqueue(title => title.ExerciseText("Café"));
        if (alterAppearance) _tour.Enqueue(title => title.Exercise(TitleAction.Appearance));
        _tour.Enqueue(title => title.Exercise(TitleAction.Start));
    }

    public bool ExerciseGameplay(DemoGame game)
    {
        if (!_inside) return false;
        if (_skipFirstUpdate)
        {
            _skipFirstUpdate = false;
            return false;
        }
        if (_arenaUpdates != 0)
        {
            if (game.TitleArenaContactObserved)
            {
                _arenaDamageObserved = true;
                _arenaUpdates = 0;
                if (!ReturnToTitle(game)) throw new InvalidOperationException("A Arena não voltou ao título.");
                return true;
            }
            if (++_arenaUpdates > 480) throw new InvalidOperationException("A Arena do roteiro não atingiu o jogador.");
            return false;
        }
        if (_phase == 1 && PlayerMenu is { Finished: false })
            return false;
        if (_phase is 1 or 3)
        {
            string name = _phase == 1 ? First : Second;
            game.ExerciseFreshTitleGame(name, _phase == 1 ? 0 : 1);
            if (PlayerMenu is not null && _phase == 1) game.ExercisePlayerMenuSave();
            else game.SaveTitleTestGame();
            game.ExerciseTitleSaveRetry(overnight: _phase == 3);
            LocalProfiles.Slot slot = _catalog.List().Single(value => value.Profile?.Name == name).Slot;
            _snapshots.Add(name, File.ReadAllBytes(_catalog.Open(slot).FilePath));
            CheckSaves();
            _phase++;
            if (name == First)
            {
                game.ExerciseTitleArena();
                _arenaUpdates = 1;
                return true;
            }
        }
        else if (_phase == 5)
        {
            game.CheckReloadedTitleGame(_cycles % 2 == 0 ? First : Second, _firstSlept);
            if ((_cycles & 15) == 0) CheckSaves();
            if (_advanceFixture && _cycles == 0)
            {
                game.ExerciseTitleSaveRetry(overnight: true);
                game.CheckReloadedTitleGame(First, firstSlept: true);
                LocalProfiles.Slot slot = _catalog.List().Single(entry => entry.Profile?.Name == First).Slot;
                _snapshots[First] = File.ReadAllBytes(_catalog.Open(slot).FilePath);
                _firstSlept = true;
            }
            _cycles++;
            if (_cycles > 4 && _cycles % 20 == 0)
            {
                long heap = GC.GetTotalMemory(false);
                _minHeap = Math.Min(_minHeap, heap);
                _maxHeap = Math.Max(_maxHeap, heap);
            }
            if (_cycles == (_targetCycles is int target ? target + 4 : 2))
            {
                CheckSaves();
                _phase = 7;
            }
        }
        if (!ReturnToTitle(game)) throw new InvalidOperationException("Falha no retorno do roteiro.");
        return true;
    }

    private bool ReturnToTitle(DemoGame game) =>
        PlayerMenu is null ? game.ReturnToTitle() : game.ExitGameplayViaPlayerMenu();

    private bool _skipFirstUpdate;

    public void EnteredGameplay(SceneResourceCounts counts, bool subscribed, int channels)
    {
        if (subscribed || counts.ActiveScenes != 1 || counts.Textures != 1 || counts.Entities <= 0)
            throw new InvalidOperationException("Publicação de gameplay inconsistente.");
        _gameChannels = Math.Max(channels, _gameChannels);
        _entries++;
        _inside = true;
        _skipFirstUpdate = true;
        if (_phase == 1) PlayerMenu?.Start();
    }

    public void ReturnedToTitle(SceneResourceCounts counts, bool subscribed, int lighting, int channels)
    {
        if (!subscribed || counts.ActiveScenes != 0 || counts.Textures != 0 || counts.Entities != 0 || lighting != 0)
            throw new InvalidOperationException("Recursos de gameplay retidos no título.");
        _titleChannels = Math.Max(channels, _titleChannels);
        _returns++;
        _inside = false;
    }

    public void OnDispose(SceneResourceCounts counts, bool subscribed, int ownedTitleChannels)
    {
        if (subscribed || ownedTitleChannels != 0 || counts.ActiveScenes != 0 || counts.Textures != 0 || counts.Entities != 0)
            throw new InvalidOperationException("O roteiro terminou com recursos retidos.");
        _disposed = true;
    }

    public void Capture(SpriteRenderer renderer, TitleScreen screen)
    {
        if (_captureDirectory is null || _phase == 0 && _titleDraws > 45) return;
        string key = screen.Page switch
        {
            TitlePage.Main when _returns > 0 => "return",
            TitlePage.Load when _snapshots.Count == 2 => "load-saved",
            TitlePage.Load when _snapshots.Count == 1 => "load-first",
            TitlePage.New when _snapshots.Count > 0 && _tour.Count <= 1 => "new-compact-ready",
            TitlePage.New when _snapshots.Count > 0 => "new-compact",
            _ => screen.Page.ToString().ToLowerInvariant(),
        };
        if (!_captures.Add(key)) return;
        using var stream = new FileStream(Path.Combine(_captureDirectory, key + ".png"), FileMode.CreateNew);
        renderer.CaptureFrame(stream);
    }

    private void CheckSaves()
    {
        foreach (LocalProfiles.Summary entry in _catalog.List())
        {
            string name = entry.Profile?.Name ?? string.Empty;
            if (!_snapshots.TryGetValue(name, out byte[]? expected)
                || !expected.AsSpan().SequenceEqual(File.ReadAllBytes(_catalog.Open(entry.Slot).FilePath)))
                throw new InvalidOperationException("O slot de outra partida foi alterado.");
        }
        if (_catalog.List().Count != _snapshots.Count) throw new InvalidOperationException("Partida fantasma.");
        if (_catalog.ReadPreferences(ignoreCorrupt: false)?.Language != "en")
            throw new InvalidOperationException("A preferência não persistiu.");
    }

    public void Report()
    {
        if (!_completed || !_disposed || _entries != _returns || !_reopen && !_arenaDamageObserved) throw new InvalidOperationException("Roteiro do título interrompido.");
        PlayerMenu?.Report();
        Console.WriteLine("TITLE " + JsonSerializer.Serialize(new
        {
            draws = _titleDraws, activeUpdates = _activeUpdates, inactiveUpdates = _inactiveUpdates, resumptions = _cycles,
            measuredCycles = _targetCycles.HasValue ? _cycles - 4 : 0, entries = _entries, returns = _returns, resizes = _resizes,
            minHeap = _minHeap == long.MaxValue ? (long?)null : _minHeap, maxHeap = _maxHeap,
            stable = new { updates = _stableUpdates, draws = _stableDraws, inactiveUpdates = _stableInactiveUpdates,
                timing = Summarize(_stableIntervals),
                updateBytes = _stableUpdateBytes, drawBytes = _stableDrawBytes },
            changes = new { timing = Summarize(_actionIntervals), updateBytes = _otherUpdateBytes, drawBytes = _otherDrawBytes },
            restart = _reopen, firstProfileSlept = _firstSlept, arenaDamageObserved = _arenaDamageObserved, captured = _captures.Count, inputSubscriptions = 0, sceneResources = 0,
            gameplayAudioChannels = _gameChannels, titleAudioChannels = _titleChannels, finalTitleAudioChannels = 0,
        }));
    }

    private static object Summarize(List<double> intervals)
    {
        intervals.Sort();
        return intervals.Count == 0 ? new { p50 = (double?)null, p95 = (double?)null, max = (double?)null }
            : new { p50 = (double?)intervals[(intervals.Count - 1) / 2], p95 = (double?)intervals[(int)Math.Ceiling(intervals.Count * .95) - 1], max = (double?)intervals[^1] };
    }
}
