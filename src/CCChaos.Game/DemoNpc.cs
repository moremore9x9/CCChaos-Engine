using CCChaos.Engine.Collision;
using CCChaos.Engine.Entities;
using Microsoft.Xna.Framework;

namespace CCChaos.Game;

internal sealed class DemoNpc
{
    private readonly MapAssets _area;
    private readonly MapAssets.NpcDefinition _definition;
    private readonly NpcPatrolNavigator _navigation;
    private readonly float _interactionRange;
    private readonly TimeSpan _responseDuration;
    private TimeSpan _responseRemaining;
    private int _interactionCount;

    public DemoCharacter Character { get; }
    public bool ResponseVisible => Character.Entity.IsActive && _responseRemaining > TimeSpan.Zero;
    public string ResponseText => _definition.ResponseText;
    public string DialogueId => _definition.DialogueId;

    public DemoNpc(MapAssets area, MapAssets.NpcDefinition definition, PlayerAssets assets,
        float interactionRange, TimeSpan responseDuration, ICollisionSource collision)
    {
        _area = area;
        _definition = definition;
        _interactionRange = interactionRange;
        _responseDuration = responseDuration;
        Character = new DemoCharacter(definition.Id, definition.Position, assets, Color.LightSkyBlue);
        _navigation = new NpcPatrolNavigator(collision, definition.Position, Character.Entity.Size,
            definition.PatrolDistance);
        SetTarget(false);
    }

    public void Update(TimeSpan elapsed, DemoCharacter player)
    {
        if (elapsed < TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(elapsed));
        _responseRemaining = elapsed >= _responseRemaining ? TimeSpan.Zero : _responseRemaining - elapsed;
        if (ResponseVisible || InteractionQuery.IsWithinRange(player.Entity, Character.Entity, _interactionRange))
        {
            Vector2 towardPlayer = player.Entity.Position - Character.Entity.Position;
            Vector2 facing = MathF.Abs(towardPlayer.X) > MathF.Abs(towardPlayer.Y)
                ? new Vector2(towardPlayer.X, 0) : new Vector2(0, towardPlayer.Y);
            Character.UpdateAnimation(facing, moving: false, elapsed);
            return;
        }

        NpcPatrolAdvance advance = _navigation.Advance(Character.Entity.Position,
            _definition.PatrolSpeed * (float)elapsed.TotalSeconds);
        Character.Entity.Position = advance.Position;
        Vector2 navigationFacing = advance.Facing == Point.Zero ? Vector2.Zero : new Vector2(advance.Facing.X, advance.Facing.Y);
        Character.UpdateAnimation(navigationFacing, advance.Movement != Vector2.Zero, elapsed);
    }

    /// <summary>Descarta a rota após uma mudança P/X; a próxima atualização replaneja sob demanda.</summary>
    public void InvalidateNavigation() => _navigation.Invalidate();

    // A cena decide a elegibilidade; não existe event bus ou dependência do NPC na fonte de input.
    public void Interact()
    {
        if (!Character.Entity.IsActive) throw new InvalidOperationException("NPC inativo não pode interagir.");
        // O contador persistido satura: um valor válido no limite não deve impedir uma nova conversa.
        if (_interactionCount < int.MaxValue) _interactionCount++;
        _responseRemaining = _responseDuration;
    }

    public void SetTarget(bool selected) => Character.OutlineColor = ResponseVisible ? Color.Gold
        : selected ? Color.Yellow : Color.CornflowerBlue;

    public State CaptureState() => new(Character.Entity.CaptureState(), _interactionCount);

    public void RestoreState(State state)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(state.Entity);
        if (state.InteractionCount < 0) throw new ArgumentOutOfRangeException(nameof(state));
        if (state.Entity.Id != Character.Entity.Id) throw new ArgumentException("Estado de outro NPC.", nameof(state));
        if (TileCollision.IsBlocked(_area.Map, new Vector2(state.Entity.X, state.Entity.Y), Character.Entity.Size))
            throw new ArgumentException("Posição restaurada do NPC está obstruída.", nameof(state));
        Character.RestoreState(state.Entity);
        _interactionCount = state.InteractionCount;
        // Temporizador, orientação, rota e progresso da animação são transitórios, sem recursos no snapshot.
        _responseRemaining = TimeSpan.Zero;
        _navigation.Reset();
        SetTarget(false);
    }

    internal sealed record State(EntityState Entity, int InteractionCount);
}
