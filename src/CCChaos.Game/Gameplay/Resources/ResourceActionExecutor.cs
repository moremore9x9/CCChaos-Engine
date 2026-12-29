using System.Globalization;
using CCChaos.Game.Farming;

namespace CCChaos.Game.Resources;

/// <summary>
/// Executa um golpe de recurso pelo mesmo caminho usado pela cena: pré-valida a recompensa,
/// muta a sessão, concede os itens e reidrata a colisão somente quando o estado mudou.
/// A cena permanece responsável por resolver o alvo e reconstruir a faixa de desenho.
/// </summary>
internal readonly record struct ResourceActionResult(bool StateChanged, string Message,
    ResourceHitResult Outcome = ResourceHitResult.Unchanged, ResourceRewardDefinition? Reward = null)
{
    public bool Accepted => Outcome is ResourceHitResult.Damaged or ResourceHitResult.BecameStump or ResourceHitResult.Removed;
}

internal sealed class ResourceActionExecutor
{
    private readonly ResourceSession _resources;
    private readonly FarmingSession _farming;
    private readonly ResourceCollisionHydrator _collision;
    private readonly string _areaId;
    private readonly Action _invalidateNavigation;
    private readonly Action _rebuildDrawState;

    public ResourceActionExecutor(ResourceSession resources, FarmingSession farming,
        ResourceCollisionHydrator collision, string areaId, Action invalidateNavigation,
        Action rebuildDrawState)
    {
        _resources = resources;
        _farming = farming;
        _collision = collision;
        _areaId = areaId;
        _invalidateNavigation = invalidateNavigation;
        _rebuildDrawState = rebuildDrawState;
    }

    public ResourceActionResult Execute(ResourceState resource, string? selectedItemId)
    {
        ArgumentNullException.ThrowIfNull(resource);
        int version = _resources.Version;
        ResourceHitOutcome outcome = _resources.ApplyHit(resource.Instance.Id, selectedItemId,
            reward => _farming.Inventory.CanAdd(reward.ItemId, reward.Quantity, _farming.Items));

        string message;
        switch (outcome.Result)
        {
            case ResourceHitResult.InventoryFull:
                return new ResourceActionResult(false, _farming.Messages.InventoryFull);
            case ResourceHitResult.WrongTool:
                return new ResourceActionResult(false, _farming.Messages.ResourceWrongTool);
            case ResourceHitResult.Unchanged:
                return new ResourceActionResult(false, _farming.Messages.Blocked);
            case ResourceHitResult.Damaged:
                return new ResourceActionResult(false, string.Format(CultureInfo.InvariantCulture,
                    _farming.Messages.ResourceDamaged, resource.Type.DisplayName, resource.RemainingHits), outcome.Result);
            case ResourceHitResult.BecameStump:
                message = string.Format(CultureInfo.InvariantCulture,
                    _farming.Messages.ResourceStump, resource.Type.DisplayName, resource.RemainingHits);
                break;
            case ResourceHitResult.Removed:
                message = string.Format(CultureInfo.InvariantCulture,
                    _farming.Messages.ResourceRemoved, resource.Type.DisplayName);
                break;
            default:
                throw new InvalidOperationException($"Resultado de recurso desconhecido: {outcome.Result}.");
        }

        ResourceRewardDefinition? appliedReward = outcome.Reward as ResourceRewardDefinition;
        if (appliedReward is not null)
        {
            int added = _farming.Inventory.Add(appliedReward.ItemId, appliedReward.Quantity, _farming.Items);
            if (added != appliedReward.Quantity)
                throw new InvalidOperationException(
                    $"A recompensa '{appliedReward.ItemId}' x{appliedReward.Quantity} não coube após a pré-validação.");
        }

        if (_resources.Version == version) return new ResourceActionResult(false, message);
        _collision.Apply(_resources, _areaId);
        _invalidateNavigation();
        _rebuildDrawState();
        return new ResourceActionResult(true, message, outcome.Result, appliedReward);
    }
}
