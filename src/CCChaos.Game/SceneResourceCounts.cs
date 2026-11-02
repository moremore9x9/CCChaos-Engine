namespace CCChaos.Game;

// Os contadores são da sessão da demo; não incluem recursos compartilhados do renderer e de Content.
internal sealed class SceneResourceCounts
{
    public int ActiveScenes { get; private set; }
    public int Textures { get; private set; }
    public int Entities { get; private set; }
    public void EntitiesAdded(int count) => Entities += count;
    public void EntitiesRemoved(int count) => Entities -= count;
    public void SceneEntered() => ActiveScenes++;
    public void SceneExited() => ActiveScenes--;
    public void TextureCreated() => Textures++;
    public void TextureDisposed() => Textures--;
}
