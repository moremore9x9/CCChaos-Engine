namespace CCChaos.Engine.Rendering;

/// <summary>Fases de um fade de tela reutilizável, independente de cena ou gameplay.</summary>
public enum ScreenFadePhase
{
    None,
    FadeOut,
    Black,
    FadeIn,
}

/// <summary>
/// Mede a opacidade de um fade de tela e sinaliza uma única vez o instante de tela preta.
/// O host decide quando iniciar, o que executar no preto e quando revelar a nova cena.
/// Não desenha, não lê input e não conhece calendário, cenas ou gameplay.
/// </summary>
public sealed class ScreenFade
{
    public static readonly TimeSpan DefaultFadeOutDuration = TimeSpan.FromMilliseconds(420);
    public static readonly TimeSpan DefaultFadeInDuration = TimeSpan.FromMilliseconds(320);

    private readonly TimeSpan _fadeOutDuration;
    private readonly TimeSpan _fadeInDuration;
    private TimeSpan _elapsed;
    private bool _transitionSignaled;

    public ScreenFade()
        : this(DefaultFadeOutDuration, DefaultFadeInDuration)
    {
    }

    public ScreenFade(TimeSpan fadeOutDuration, TimeSpan fadeInDuration)
    {
        if (fadeOutDuration <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(fadeOutDuration), "O fade de saída deve ser positivo.");
        if (fadeInDuration <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(fadeInDuration), "O fade de entrada deve ser positivo.");
        _fadeOutDuration = fadeOutDuration;
        _fadeInDuration = fadeInDuration;
    }

    public ScreenFadePhase Phase { get; private set; }
    public bool IsActive => Phase != ScreenFadePhase.None;
    public bool BlocksGameplay => IsActive;
    public bool IsBlack => Phase == ScreenFadePhase.Black;

    /// <summary>Verdadeiro somente na primeira consulta após a tela atingir o preto.</summary>
    public bool ReadyToTransition => Phase == ScreenFadePhase.Black && !_transitionSignaled;

    /// <summary>Opacidade do preto sobre a apresentação: 0 transparente, 1 totalmente preto.</summary>
    public float Opacity => Phase switch
    {
        ScreenFadePhase.FadeOut => Ratio(_elapsed, _fadeOutDuration),
        ScreenFadePhase.Black => 1f,
        ScreenFadePhase.FadeIn => 1f - Ratio(_elapsed, _fadeInDuration),
        _ => 0f,
    };

    /// <summary>Inicia uma nova saída para o preto; reexecutar durante um fade não reinicia o relógio.</summary>
    public void Start()
    {
        if (IsActive) return;
        Phase = ScreenFadePhase.FadeOut;
        _elapsed = TimeSpan.Zero;
        _transitionSignaled = false;
    }

    /// <summary>Avança o fade com o tempo de apresentação recebido do host.</summary>
    public void Update(TimeSpan elapsed)
    {
        if (elapsed < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(elapsed), "O tempo de fade não pode ser negativo.");
        if (!IsActive || elapsed == TimeSpan.Zero) return;

        _elapsed += elapsed;
        if (Phase == ScreenFadePhase.FadeOut && _elapsed >= _fadeOutDuration)
        {
            Phase = ScreenFadePhase.Black;
            _elapsed = TimeSpan.Zero;
        }
        else if (Phase == ScreenFadePhase.FadeIn && _elapsed >= _fadeInDuration)
        {
            Phase = ScreenFadePhase.None;
            _elapsed = TimeSpan.Zero;
            _transitionSignaled = false;
        }
    }

    /// <summary>Consome o aviso de tela preta; retorna verdadeiro no máximo uma vez por fade.</summary>
    public bool ConsumeTransitionReady()
    {
        if (!ReadyToTransition) return false;
        _transitionSignaled = true;
        return true;
    }

    /// <summary>Revela a apresentação a partir do preto; sem fade ativo, não faz nada.</summary>
    public void FadeIn()
    {
        if (!IsActive) return;
        Phase = ScreenFadePhase.FadeIn;
        _elapsed = TimeSpan.Zero;
        _transitionSignaled = false;
    }

    public void Reset()
    {
        Phase = ScreenFadePhase.None;
        _elapsed = TimeSpan.Zero;
        _transitionSignaled = false;
    }

    private static float Ratio(TimeSpan elapsed, TimeSpan duration)
    {
        if (duration <= TimeSpan.Zero) return 1f;
        double ratio = elapsed.Ticks / (double)duration.Ticks;
        return (float)Math.Clamp(ratio, 0d, 1d);
    }
}
