namespace CCChaos.Game;

// Diagnóstico explícito: as coletas completas só acontecem no modo --scene-cycles.
internal sealed class SceneStressCheck(int target)
{
    private const int WarmupTransitions = 64;
    private long _lastObserved = -1;
    private long _minimumBytes = long.MaxValue;
    private long _maximumBytes;

    public bool Completed { get; private set; }

    public void Observe(long transitions, SceneResourceCounts resources, int expectedEntities)
    {
        if (resources.ActiveScenes != 1 || resources.Textures != 1)
            throw new InvalidOperationException("A cena deve possuir exatamente uma textura e uma ativação viva.");
        if (resources.Entities != expectedEntities) throw new InvalidOperationException("Contagem de entidades ativas inválida.");
        if (transitions == _lastObserved) return;
        _lastObserved = transitions;
        long measured = transitions - WarmupTransitions;
        if (measured < 0) return;
        if (measured == 0 || measured % Math.Max(1, target / 4) == 0 || measured == target)
        {
            long managedBytes = GC.GetTotalMemory(forceFullCollection: true);
            _minimumBytes = Math.Min(_minimumBytes, managedBytes);
            _maximumBytes = Math.Max(_maximumBytes, managedBytes);
            Console.WriteLine($"Cenas: {measured}/{target} após aquecimento; ativas={resources.ActiveScenes}; texturas={resources.Textures}; entidades={resources.Entities}; heap gerenciado={managedBytes} bytes; RSS={Environment.WorkingSet} bytes.");
        }

        if (measured >= target)
        {
            Completed = true;
            Console.WriteLine($"Transições concluídas: {target}; heap observado de {_minimumBytes} a {_maximumBytes} bytes.");
        }
    }
}
