using CCChaos.Engine.Collision;
using CCChaos.Engine.Entities;
using Microsoft.Xna.Framework;

namespace CCChaos.Game;

// O slot captura a área ativa; as demais áreas continuam reiniciando conforme a política da demonstração.
internal sealed record DemoSaveData
{
    public required string AreaId { get; init; }
    public required EntityState Player { get; init; }
    public required DemoNpc.State[] Npcs { get; init; }
    public required DemoAudioSettings Audio { get; init; }

    public int Validate(MapAssets[] maps, Vector2 playerSize)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(AreaId);
        ArgumentNullException.ThrowIfNull(Player);
        ArgumentNullException.ThrowIfNull(Npcs);
        ArgumentNullException.ThrowIfNull(Audio);
        Audio.Validate();
        int index = Array.FindIndex(maps, map => map.Id == AreaId);
        if (index < 0) throw new InvalidDataException($"Área salva não existe: '{AreaId}'.");
        MapAssets area = maps[index];
        var playerPosition = new Vector2(Player.X, Player.Y);
        if (Player.Id != "player" || TileCollision.IsBlocked(area.Map, playerPosition, playerSize))
            throw new InvalidDataException("Identidade/posição do jogador salvo inválida.");
        foreach (MapAssets.Transition transition in area.Transitions)
            if (transition.Region.Intersects(playerPosition, playerSize)) throw new InvalidDataException("Jogador salvo sobre um portal.");
        if (Npcs.Length != area.Npcs.Count) throw new InvalidDataException("O save não corresponde ao conjunto de NPCs da área.");
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (DemoNpc.State state in Npcs)
        {
            ArgumentNullException.ThrowIfNull(state);
            ArgumentNullException.ThrowIfNull(state.Entity);
            if (!ids.Add(state.Entity.Id) || !area.Npcs.Any(npc => npc.Id == state.Entity.Id)
                || state.InteractionCount < 0
                || TileCollision.IsBlocked(area.Map, new Vector2(state.Entity.X, state.Entity.Y), playerSize))
                throw new InvalidDataException("Estado de NPC salvo inválido, desconhecido ou repetido.");
        }
        return index;
    }
}
