namespace CCChaos.Game;

// Os contadores são da sessão da demo; não incluem recursos compartilhados do renderer e de Content.
// A cena atual não possui textura própria (o marcador foi removido na Fase 32), então o valor esperado é 0.
internal sealed class SceneResourceCounts
{
    public int ActiveScenes { get; private set; }
    public int Textures { get; private set; }
    public int Entities { get; private set; }
    public void EntitiesAdded(int count) => Entities += count;
    public void EntitiesRemoved(int count) => Entities -= count;
    public void SceneEntered() => ActiveScenes++;
    public void SceneExited() => ActiveScenes--;
}
