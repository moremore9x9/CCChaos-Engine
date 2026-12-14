using CCChaos.Engine.Combat;
using CCChaos.Game.Combat;
using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;

namespace CCChaos.Game.Tools;

/// <summary>Resultado de um passo da ação de ferramenta; o impacto é sinalizado no máximo uma vez.</summary>
internal readonly record struct ToolActionAdvance(AttackPhase Phase, bool Impact, bool Completed);

/// <summary>
/// Estado Game-owned de uma ação de ferramenta. A linha de tempo genérica da Engine mede o
/// tempo de gameplay; o alvo, a direção e o item ficam travados desde a aceitação.
/// </summary>
internal sealed class ToolActionState
{
    private static readonly TimeSpan HeavyDownPreparation = TimeSpan.FromMilliseconds(230);
    private static readonly TimeSpan HeavyOtherPreparation = TimeSpan.FromMilliseconds(180);
    private static readonly TimeSpan WaterPreparation = TimeSpan.FromMilliseconds(175);
    private static readonly TimeSpan GenericPreparation = TimeSpan.FromMilliseconds(120);
    private static readonly TimeSpan Active = TimeSpan.FromMilliseconds(40);
    private static readonly TimeSpan HeavyDownRecovery = TimeSpan.FromMilliseconds(205);
    private static readonly TimeSpan HeavyOtherRecovery = TimeSpan.FromMilliseconds(255);
    private static readonly TimeSpan WaterRecovery = TimeSpan.FromMilliseconds(460);
    private static readonly TimeSpan GenericRecovery = TimeSpan.FromMilliseconds(140);

    private AttackTimeline? _timeline;
    private bool _impactEmitted;

    public string? ItemId { get; private set; }
    public Point Facing { get; private set; }
    public Point? Tile { get; private set; }
    public bool HadTarget => Tile.HasValue;
    public AttackPhase Phase => _timeline?.Phase ?? AttackPhase.Idle;
    public bool IsActive => _timeline?.IsAttacking == true;
    public int PosePhase => Phase switch
    {
        AttackPhase.Active => 1,
        AttackPhase.Recovery => 2,
        _ => 0,
    };

    /// <summary>Inicia somente quando ocioso; um segundo input durante a ação não é enfileirado.</summary>
    public bool Begin(string itemId, Point facing, Point? tile, bool exhausted)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(itemId);
        if (IsActive) return false;

        (TimeSpan preparation, TimeSpan recovery) = Timings(itemId, facing);
        if (exhausted)
        {
            preparation = Scale(preparation, PlayerEnergyState.ExhaustedToolDurationMultiplier);
            recovery = Scale(recovery, PlayerEnergyState.ExhaustedToolDurationMultiplier);
        }

        _timeline = new AttackTimeline(preparation, Active, recovery);
        ItemId = itemId;
        Facing = facing;
        Tile = tile;
        _impactEmitted = false;
        return _timeline.Begin();
    }

    public ToolActionAdvance Advance(TimeSpan elapsed)
    {
        if (_timeline is null) return default;
        AttackAdvance advance = _timeline.Advance(elapsed);
        bool impact = advance.ActiveWindowTouched && !_impactEmitted;
        if (impact) _impactEmitted = true;
        if (advance.Completed)
        {
            _timeline = null;
            return new ToolActionAdvance(advance.Phase, impact, true);
        }
        return new ToolActionAdvance(advance.Phase, impact, false);
    }

    public bool CancelIfSelectionChanged(string? selectedItemId)
    {
        if (!IsActive || string.Equals(ItemId, selectedItemId, StringComparison.Ordinal)) return false;
        Cancel();
        return true;
    }

    public void Cancel()
    {
        _timeline = null;
        ItemId = null;
        Tile = null;
    }

    /// <summary>Custos de referência de nível 0; adaptações documentadas para o conteúdo atual.</summary>
    public static float EnergyCost(string? itemId, bool succeeded) => itemId switch
    {
        FarmingItemIds.Axe or FarmingItemIds.Pickaxe => succeeded ? 2f : 1f,
        FarmingItemIds.Hoe => 2f,
        FarmingItemIds.WateringCan => succeeded ? 2f : 0f,
        _ => 0f,
    };

    private static (TimeSpan Preparation, TimeSpan Recovery) Timings(string itemId, Point facing)
    {
        if (itemId == FarmingItemIds.WateringCan)
            return (WaterPreparation, WaterRecovery);
        if (itemId is FarmingItemIds.Axe or FarmingItemIds.Pickaxe or FarmingItemIds.Hoe)
        {
            bool down = facing.Y > 0;
            return down
                ? (HeavyDownPreparation, HeavyDownRecovery)
                : (HeavyOtherPreparation, HeavyOtherRecovery);
        }
        return (GenericPreparation, GenericRecovery);
    }

    private static TimeSpan Scale(TimeSpan duration, float multiplier) =>
        TimeSpan.FromTicks(Math.Max(1, (long)Math.Round(duration.Ticks * multiplier)));
}
