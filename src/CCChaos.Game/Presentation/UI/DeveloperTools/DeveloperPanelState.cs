using System.Security.Cryptography;
using System.Text.Json;
using CCChaos.Engine.Simulation;
using CCChaos.Engine.UI;
using CCChaos.Game.Farming;

namespace CCChaos.Game;

internal enum DeveloperPanelPage
{
    Overview,
    Time,
    Weather,
    Farm,
    Gold,
    Player,
    Npcs,
    World,
    Combat,
    Engine,
}

internal sealed class DeveloperPanelState
{
    private readonly ScrollWindow _scroll = new();

    public bool IsOpen { get; private set; }
    public DeveloperPanelPage Page { get; private set; }
    public int FocusedControl { get; private set; } = -1;
    public int ScrollOffset => _scroll.First;
    public int PendingDays { get; private set; }
    public int RequestedDays { get; private set; }
    public int CompletedDays { get; private set; }

    public static bool CanOpen(bool enabled, bool activeSession, bool applicationActive,
        bool textCapture, bool modalOpen, bool transitionPending, bool playerDefeated, bool playableTime) =>
        enabled && activeSession && applicationActive && !textCapture && !modalOpen
        && !transitionPending && !playerDefeated && playableTime;

    public void Open()
    {
        IsOpen = true;
        Page = DeveloperPanelPage.Overview;
        FocusedControl = -1;
        _scroll.Reset();
        CancelAdvance();
    }

    public void Close()
    {
        IsOpen = false;
        FocusedControl = -1;
        CancelAdvance();
    }

    public void SelectPage(DeveloperPanelPage page)
    {
        if (!Enum.IsDefined(page)) throw new ArgumentOutOfRangeException(nameof(page));
        Page = page;
        FocusedControl = -1;
        _scroll.Reset();
    }

    public void SetFocusedControl(int control, int controlCount, int visibleCount)
    {
        if (controlCount < 0 || control < -1 || control >= controlCount)
            throw new ArgumentOutOfRangeException(nameof(control));
        if (visibleCount <= 0) throw new ArgumentOutOfRangeException(nameof(visibleCount));
        FocusedControl = control;
        if (control >= 0) _scroll.Reveal(control, controlCount, visibleCount);
        _scroll.Move(0, controlCount, visibleCount);
    }

    public void MoveFocus(int direction, int controlCount, int visibleCount)
    {
        if (controlCount <= 0) { FocusedControl = -1; return; }
        int next = FocusedControl < 0
            ? direction < 0 ? controlCount - 1 : 0
            : (FocusedControl + Math.Sign(direction) + controlCount) % controlCount;
        SetFocusedControl(next, controlCount, visibleCount);
    }

    public void MoveScroll(int direction, int controlCount, int visibleCount)
    {
        if (direction == 0 || controlCount <= visibleCount) return;
        _scroll.Move(Math.Sign(direction), controlCount, visibleCount);
        if (FocusedControl >= 0) SetFocusedControl(FocusedControl, controlCount, visibleCount);
    }

    public bool StartAdvance(int days)
    {
        if (days is < 1 or > 7 || PendingDays > 0) return false;
        RequestedDays = days;
        CompletedDays = 0;
        PendingDays = days;
        return true;
    }

    public void CompleteDay()
    {
        if (PendingDays <= 0) throw new InvalidOperationException("Não há transição diária pendente.");
        PendingDays--;
        CompletedDays++;
    }

    public void CancelAdvance()
    {
        PendingDays = 0;
        RequestedDays = 0;
        CompletedDays = 0;
    }
}

/// <summary>
/// Resultado da tentativa de capturar o snapshot opcional antes de uma transição diária.
/// O snapshot permite rewind, mas só o sono voluntário é bloqueado por sua ausência; o
/// colapso obrigatório (energia ou 26:00) precisa concluir mesmo sem um snapshot restaurável.
/// </summary>
internal readonly record struct DeveloperTransitionSnapshotAttempt(
    DeveloperSnapshot? Snapshot, string? Failure)
{
    public bool Captured => Snapshot is not null;

    public bool BlocksTransition(bool voluntarySleep) =>
        Snapshot is null && Failure is not null && voluntarySleep;
}

internal sealed class DeveloperSnapshot
{
    public const int CurrentVersion = 1;

    private readonly DemoSaveData _state;
    private readonly NpcRuntimeState[] _npcRuntimeStates;

    public int Version { get; }
    public Guid SessionId { get; }
    public string ProfileIdentity { get; }
    public DemoSaveData State => Clone(_state);
    public NpcRuntimeState[] NpcRuntimeStates => Clone(_npcRuntimeStates);
    public SimulationClockState CapturedClock { get; }
    public int HotbarIndex { get; }
    public float CameraZoom { get; }
    public bool CollapseBlocked { get; }
    public bool CombatDemo { get; }
    public bool TemporalOverrideUnsimulated { get; }
    public string Hash { get; }

    private DeveloperSnapshot(Guid sessionId, string profileIdentity, DemoSaveData state,
        NpcRuntimeState[] npcRuntimeStates, SimulationClockState capturedClock, int hotbarIndex,
        float cameraZoom, bool collapseBlocked, bool combatDemo, bool temporalOverrideUnsimulated)
    {
        Version = CurrentVersion;
        SessionId = sessionId;
        ProfileIdentity = profileIdentity;
        _state = state;
        _npcRuntimeStates = npcRuntimeStates;
        CapturedClock = capturedClock;
        HotbarIndex = hotbarIndex;
        CameraZoom = cameraZoom;
        CollapseBlocked = collapseBlocked;
        CombatDemo = combatDemo;
        TemporalOverrideUnsimulated = temporalOverrideUnsimulated;
        Hash = ComputeHash();
    }

    public static DeveloperSnapshot Create(Guid sessionId, string profileIdentity,
        DemoSaveData state, NpcRuntimeState[] npcRuntimeStates, SimulationClockState capturedClock,
        int hotbarIndex, float cameraZoom,
        bool collapseBlocked, bool combatDemo, bool temporalOverrideUnsimulated)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(profileIdentity);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(npcRuntimeStates);
        if (sessionId == Guid.Empty) throw new ArgumentException("A sessão precisa de identidade.", nameof(sessionId));
        if (hotbarIndex is < 0 or >= Inventory.SlotCount) throw new ArgumentOutOfRangeException(nameof(hotbarIndex));
        if (!float.IsFinite(cameraZoom) || cameraZoom is <= 0 or > 10)
            throw new ArgumentOutOfRangeException(nameof(cameraZoom));
        ValidateClock(capturedClock);
        return new(sessionId, profileIdentity, Clone(state), Clone(npcRuntimeStates), capturedClock,
            hotbarIndex, cameraZoom, collapseBlocked, combatDemo, temporalOverrideUnsimulated);
    }

    public bool Validate(Guid sessionId, string profileIdentity) =>
        Version == CurrentVersion && SessionId == sessionId
        && string.Equals(ProfileIdentity, profileIdentity, StringComparison.Ordinal)
        && ValidRoster()
        && HotbarIndex is >= 0 and < Inventory.SlotCount
        && float.IsFinite(CameraZoom) && CameraZoom is > 0 and <= 10
        && IsValidClock(CapturedClock)
        && string.Equals(Hash, ComputeHash(), StringComparison.Ordinal);

    public string ComputeHash()
    {
        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(new HashPayload(Version, SessionId,
            ProfileIdentity, _state, _npcRuntimeStates, CapturedClock, HotbarIndex, CameraZoom,
            CollapseBlocked, CombatDemo, TemporalOverrideUnsimulated));
        return Convert.ToHexString(SHA256.HashData(bytes));
    }

    private sealed record HashPayload(int Version, Guid SessionId, string ProfileIdentity,
        DemoSaveData State, NpcRuntimeState[] NpcRuntimeStates, SimulationClockState CapturedClock,
        int HotbarIndex, float CameraZoom, bool CollapseBlocked, bool CombatDemo,
        bool TemporalOverrideUnsimulated);

    private static void ValidateClock(SimulationClockState state)
    {
        if (state.RateNumerator != DemoSaveData.SimulationRateNumerator
            || state.RateDenominator != DemoSaveData.SimulationRateDenominator)
            throw new ArgumentException("A taxa do snapshot não corresponde ao relógio do vale.", nameof(state));
        var clock = new SimulationClock(state.RateNumerator, state.RateDenominator);
        clock.ValidateState(state);
    }

    private static bool IsValidClock(SimulationClockState state)
    {
        try { ValidateClock(state); return true; }
        catch (Exception exception) when (exception is ArgumentException or ArgumentOutOfRangeException)
        { return false; }
    }

    private bool ValidRoster()
    {
        if (_state.Npcs is null || _npcRuntimeStates.Length != _state.Npcs.Length) return false;
        var persistent = new Dictionary<string, DemoNpc.State>(StringComparer.Ordinal);
        foreach (DemoNpc.State state in _state.Npcs)
        {
            if (state?.Entity is null || !persistent.TryAdd(state.Entity.Id, state)) return false;
        }
        var runtimeIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (NpcRuntimeState? state in _npcRuntimeStates)
        {
            if (state is null || string.IsNullOrWhiteSpace(state.NpcId)
                || !runtimeIds.Add(state.NpcId)
                || !persistent.TryGetValue(state.NpcId, out DemoNpc.State? saved)) return false;
            string expectedArea = saved.AreaId ?? State.AreaId;
            if (!string.Equals(expectedArea, state.AreaId, StringComparison.Ordinal)) return false;
        }
        return true;
    }

    private static DemoSaveData Clone(DemoSaveData state) =>
        JsonSerializer.Deserialize<DemoSaveData>(JsonSerializer.SerializeToUtf8Bytes(state))
        ?? throw new InvalidDataException("Não foi possível congelar o estado do snapshot.");

    private static NpcRuntimeState[] Clone(NpcRuntimeState[] states) =>
        JsonSerializer.Deserialize<NpcRuntimeState[]>(JsonSerializer.SerializeToUtf8Bytes(states))
        ?? throw new InvalidDataException("Não foi possível congelar os snapshots de NPC.");
}

internal sealed class DeveloperSnapshotHistory
{
    public const int MaximumSnapshots = 7;
    private readonly List<DeveloperSnapshot> _snapshots = new(MaximumSnapshots);
    public int Count => _snapshots.Count;
    public DeveloperSnapshot? Latest => _snapshots.Count == 0 ? null : _snapshots[^1];

    public void Add(DeveloperSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (snapshot.Version != DeveloperSnapshot.CurrentVersion
            || !snapshot.Validate(snapshot.SessionId, snapshot.ProfileIdentity))
            throw new InvalidDataException("Snapshot de desenvolvedor inválido.");
        if (_snapshots.Count == MaximumSnapshots) _snapshots.RemoveAt(0);
        _snapshots.Add(snapshot);
    }

    public bool RemoveLatest(DeveloperSnapshot expected)
    {
        ArgumentNullException.ThrowIfNull(expected);
        if (!ReferenceEquals(Latest, expected)) return false;
        _snapshots.RemoveAt(_snapshots.Count - 1);
        return true;
    }

    public void Clear() => _snapshots.Clear();
}
