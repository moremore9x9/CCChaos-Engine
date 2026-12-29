using CCChaos.Engine.Input;
using CCChaos.Engine.Randomness;
using CCChaos.Engine.Simulation;

namespace CCChaos.Game.Fishing;

/// <summary>Resultado resumido de uma sessão de minijogo, usado em testes e na captura.</summary>
internal readonly record struct FishingMinigameResult(
    bool Captured, bool Perfect, bool TreasureCollected, bool TimedOut,
    double ElapsedSeconds, long Steps, double FinalProgress);

/// <summary>
/// Minijogo de pesca determinístico em passos fixos. A barra sobe enquanto a ação é segurada
/// (<see cref="HoldInputTracker{TAction}"/> da Engine) e cai ao soltar; o peixe se move por
/// decisões derivadas de RNG determinístico, de modo que seed + inputs reproduzem o resultado.
/// </summary>
internal sealed class FishingMinigame
{
    private const int FishRandomChannel = 0x11;
    private const int TreasureRandomChannel = 0x22;

    private readonly FishingMinigameRules _rules;
    private readonly FishingSpeciesDefinition _species;
    private readonly double _barSize;
    private readonly double _escapePenaltyMultiplier;
    private readonly bool _firstCatch;
    private readonly FixedStepTimeline _timeline;
    private readonly double _stepSeconds;
    private readonly DeterministicRandom _fishRandom;
    private readonly DeterministicRandom _treasureRandom;
    private readonly FishingBehaviorDefinition _profile;
    private readonly double _fishSpeed;
    private readonly double _amplitude;
    private readonly double _predictability;
    private readonly int _decisionSteps;
    private int _decisionCountdown;
    private bool _finished;
    private double _treasureAppearRemaining;

    public double BarY { get; private set; }
    public double BarVelocity { get; private set; }
    public double FishY { get; private set; }
    public double FishTargetY { get; private set; }
    public double Progress { get; private set; }
    public double ElapsedSeconds { get; private set; }
    public bool TreasureScheduled { get; private set; }
    public double TreasureAppearDelaySeconds { get; private set; }
    public bool TreasurePresent { get; private set; }
    public double TreasureY { get; private set; }
    public double TreasureElapsed { get; private set; }
    public double TreasureHold { get; private set; }
    public double TreasureProgress => Math.Clamp(TreasureHold / _rules.TreasureHoldSeconds, 0, 1);
    public bool TreasureCollected { get; private set; }
    public long Steps => _timeline.TotalSteps;
    public bool IsFinished => _finished;
    public bool Captured { get; private set; }
    public bool Perfect { get; private set; }
    public bool TimedOut { get; private set; }
    public int MissedSteps { get; private set; }
    public string ItemId => _species.ItemId;
    public FishingSpeciesDefinition Species => _species;
    public double BarSize => _barSize;

    public FishingMinigame(ulong encounterSeed, FishingMinigameRules rules,
        FishingSpeciesDefinition species, double barSizeBonus, double escapePenaltyMultiplier,
        FishingBehaviorDefinition? profile = null, double treasureChanceBonus = 0,
        bool firstCatch = false)
    {
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(species);
        ArgumentOutOfRangeException.ThrowIfNegative(barSizeBonus);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(escapePenaltyMultiplier);
        if (!double.IsFinite(treasureChanceBonus))
            throw new ArgumentOutOfRangeException(nameof(treasureChanceBonus));
        _rules = rules;
        _species = species;
        _profile = profile ?? DefaultProfile(species.Behavior);
        _stepSeconds = rules.StepMilliseconds / 1000.0;
        _barSize = Math.Clamp(rules.BaseBarSize + barSizeBonus, 0.12, 0.6);
        _escapePenaltyMultiplier = escapePenaltyMultiplier;
        _firstCatch = firstCatch;
        Progress = firstCatch ? 0.1 : 0.3;
        _timeline = new FixedStepTimeline(TimeSpan.FromMilliseconds(rules.StepMilliseconds).Ticks);
        double difficulty = Math.Clamp(species.Difficulty - 1, 0, 9);
        _fishSpeed = Math.Max(0.08,
            (0.18 + species.Difficulty * 0.055) * _profile.SpeedMultiplier * (1 + difficulty * 0.06));
        _amplitude = Math.Clamp(_profile.Amplitude * (1 + difficulty * 0.03), 0.05, 1);
        _predictability = Math.Clamp(_profile.Predictability - difficulty * 0.03, 0, 1);
        double interval = _profile.DecisionIntervalSeconds / (1 + difficulty * 0.06);
        _decisionSteps = Math.Max(1, (int)Math.Round(interval / _stepSeconds));
        _decisionCountdown = _decisionSteps;
        _fishRandom = new DeterministicRandom(DeterministicRandom.DeriveSeed(encounterSeed, FishRandomChannel));
        _treasureRandom = new DeterministicRandom(DeterministicRandom.DeriveSeed(encounterSeed, TreasureRandomChannel));
        // Como no BobberBar original: barra encostada no fundo, peixe parte do fundo
        // (508/548 no trilho original) e o alvo inicial é derivado da dificuldade
        // ((100 - difficulty) / 100), sem teleportar o peixe para longe da barra.
        BarY = 1 - _barSize / 2;
        FishY = 0.95;
        double difficultyFraction = Math.Clamp(species.Difficulty, 1, 10) / 10.0;
        FishTargetY = Math.Clamp(1 - difficultyFraction, 0.06, 0.94);
        double chance = Math.Clamp(rules.TreasureChance + treasureChanceBonus, 0, 1);
        if (_treasureRandom.NextUnitDouble() < chance)
        {
            // No BobberBar original o baú surge entre 1 e 3 segundos após o início.
            TreasureScheduled = true;
            TreasureAppearDelaySeconds = _treasureRandom.NextDouble(1.0, 3.0);
            _treasureAppearRemaining = TreasureAppearDelaySeconds;
            TreasureY = _treasureRandom.NextDouble(0.12, 0.88);
        }
    }

    private static FishingBehaviorDefinition DefaultProfile(FishingBehavior behavior) => behavior switch
    {
        FishingBehavior.Smooth => new(behavior, 0.8, 1.6, 0.65, 0, 0.35),
        FishingBehavior.Dart => new(behavior, 1.35, 0.5, 0.88, 0, 0),
        FishingBehavior.Sink => new(behavior, 0.95, 1.0, 0.45, 0.28, 0.15),
        FishingBehavior.Rise => new(behavior, 0.95, 1.0, 0.45, -0.28, 0.15),
        _ => new(behavior, 1.0, 1.1, 0.8, 0, 0.1),
    };

    public void Update(TimeSpan elapsed, HoldInputTracker<DemoAction> input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (_finished) return;
        HoldInputSample sample = input.Sample(DemoAction.UseTool);
        int steps = _timeline.Advance(elapsed);
        for (int step = 0; step < steps && !_finished; step++)
            Tick(sample.IsHeld);
    }

    internal void Step(bool held)
    {
        if (_finished) return;
        _timeline.Advance(TimeSpan.FromMilliseconds(_rules.StepMilliseconds));
        Tick(held);
    }

    private void Tick(bool held)
    {
        double dt = _stepSeconds;
        ElapsedSeconds += dt;

        double lift = held ? -_rules.BarLift : _rules.Gravity;
        BarVelocity = Math.Clamp(BarVelocity + lift * dt, -_rules.MaxBarSpeed, _rules.MaxBarSpeed);
        BarY += BarVelocity * dt;
        double halfBar = _barSize / 2;
        if (BarY < halfBar)
        {
            BarY = halfBar;
            BarVelocity = 0;
        }
        else if (BarY > 1 - halfBar)
        {
            BarY = 1 - halfBar;
            BarVelocity = 0;
        }

        if (--_decisionCountdown <= 0)
        {
            _decisionCountdown = _decisionSteps;
            FishTargetY = NextFishTarget();
        }
        double delta = FishTargetY - FishY;
        double maxStep = _fishSpeed * dt;
        if (Math.Abs(delta) <= maxStep) FishY = FishTargetY;
        else FishY += Math.Sign(delta) * maxStep;
        FishY = Math.Clamp(FishY, 0.05, 0.95);

        bool inZone = Math.Abs(FishY - BarY) <= halfBar + _rules.FishHalfSize;
        if (inZone) Progress += _rules.BaseGainPerSecond * dt;
        else
        {
            // Como no BobberBar original: antes da primeira captura o progresso não cai;
            // depois, a perda é 3/1000 por frame (0.18/s), modulada pelo acessório.
            if (!_firstCatch)
                Progress -= _rules.BaseLossPerSecond * _escapePenaltyMultiplier * dt;
            MissedSteps++;
        }
        Progress = Math.Clamp(Progress, 0, 1);

        if (TreasureScheduled && !TreasurePresent && !TreasureCollected && _treasureAppearRemaining > 0)
        {
            _treasureAppearRemaining -= dt;
            if (_treasureAppearRemaining <= 0)
            {
                _treasureAppearRemaining = 0;
                TreasurePresent = true;
                TreasureElapsed = 0;
                TreasureHold = 0;
            }
        }

        if (TreasurePresent && !TreasureCollected)
        {
            TreasureElapsed += dt;
            if (Math.Abs(BarY - TreasureY) <= halfBar + 0.03)
            {
                TreasureHold += dt;
                if (TreasureHold >= _rules.TreasureHoldSeconds)
                {
                    TreasureHold = _rules.TreasureHoldSeconds;
                    TreasureCollected = true;
                }
            }
            else
            {
                // Como no BobberBar original: o progresso decai (0,01/frame = 0,6/s),
                // em vez de zerar assim que a barra se afasta do baú.
                TreasureHold = Math.Max(0,
                    TreasureHold - 0.6 * _rules.TreasureHoldSeconds * dt);
            }
            if (!TreasureCollected && TreasureElapsed >= _rules.TreasureWindowSeconds)
            {
                TreasurePresent = false;
                TreasureHold = 0;
            }
        }

        if (Progress >= 1)
        {
            Captured = true;
            Perfect = MissedSteps == 0;
            _finished = true;
        }
        else if (Progress <= 0)
        {
            DiscardTreasureOnEscape();
            _finished = true;
        }
        else if (ElapsedSeconds >= _rules.TimeoutSeconds)
        {
            TimedOut = true;
            DiscardTreasureOnEscape();
            _finished = true;
        }
    }

    /// <summary>Uma fuga/timeout não entrega tesouro: o resultado precisa refletir só capturas válidas.</summary>
    private void DiscardTreasureOnEscape()
    {
        TreasureCollected = false;
        TreasureHold = 0;
        TreasurePresent = false;
        _treasureAppearRemaining = 0;
    }

    private double NextFishTarget()
    {
        if (_fishRandom.NextUnitDouble() < _predictability) return FishTargetY;
        double roll = _fishRandom.NextUnitDouble();
        return Math.Clamp(0.5 + _profile.Bias + (roll - 0.5) * 2 * _amplitude, 0.06, 0.94);
    }

    public FishingMinigameResult Result => new(Captured, Perfect, TreasureCollected, TimedOut,
        ElapsedSeconds, Steps, Progress);
}
