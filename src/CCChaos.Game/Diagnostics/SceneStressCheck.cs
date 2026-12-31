namespace CCChaos.Game;

// Diagnóstico explícito: as coletas completas só acontecem no modo --scene-cycles.
internal sealed class SceneStressCheck(int target)
{
    private const int WarmupTransitions = 64;
    private long _lastObserved = -1;
    private long _minimumBytes = long.MaxValue;
    private long _maximumBytes;
    private int _lightingResources;
    private readonly Dictionary<string, (int Transitions, int Entities, int RainPlaying)> _areas = new(StringComparer.Ordinal);

    public bool RequestsScaleChange => !Completed && _lastObserved >= 0 && _lastObserved % 64 == 0;
    public bool RequestsResize => !Completed && _lastObserved > 0 && _lastObserved % 128 == 0;
    public int ResizeDelta => _lastObserved % 256 == 0 ? 0 : 16;
    public int ScaleChanges { get; set; }
    public int Resizes { get; set; }

    public bool Completed { get; private set; }

    public void Observe(long transitions, SceneResourceCounts resources, DemoScene scene,
        int lightingResources, int ownedChannels, bool weatherPlaying)
    {
        if (resources.ActiveScenes != 1 || resources.Textures != 0)
            throw new InvalidOperationException("A cena deve possuir uma ativação viva e nenhuma textura própria.");
        if (_lightingResources == 0) _lightingResources = lightingResources;
        if (resources.Entities != scene.EntityCount || lightingResources <= 0
            || lightingResources != _lightingResources || ownedChannels is not (0 or 4))
            throw new InvalidOperationException("Contagem de entidades, luz ou áudio inválida.");
        if (weatherPlaying && scene.OutdoorWeather != Calendar.WeatherKind.Rain)
            throw new InvalidOperationException("O loop de chuva permaneceu ativo em área protegida.");
        if (transitions == _lastObserved) return;
        _lastObserved = transitions;
        long measured = transitions - WarmupTransitions;
        if (measured < 0) return;
        if (measured > 0)
        {
            _areas.TryGetValue(scene.AreaId, out var area);
            _areas[scene.AreaId] = (area.Transitions + 1, resources.Entities,
                area.RainPlaying + (weatherPlaying ? 1 : 0));
        }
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
            foreach (var (id, area) in _areas)
                Console.WriteLine($"Área {id}: trocas={area.Transitions}; entidades={area.Entities}; "
                    + $"chuva em reprodução={area.RainPlaying}; luz={lightingResources}; canais próprios={ownedChannels}.");
            Console.WriteLine($"Transições concluídas: {target}; heap observado de {_minimumBytes} a {_maximumBytes} bytes; "
                + $"trocas de escala={ScaleChanges}; redimensionamentos={Resizes}.");
        }
    }
}
