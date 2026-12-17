namespace CCChaos.Game.Farming.Greenhouse;

/// <summary>Estado explícito de restauração da estufa.</summary>
internal enum GreenhouseRestorationState
{
    /// <summary>Estufa inicial, sem restauração e sem cultivo utilizável.</summary>
    Unrestored = 0,

    /// <summary>Estufa restaurada e funcional.</summary>
    Restored = 1,
}

/// <summary>
/// Estado imutável da estufa. Um estado novo começa em <see cref="GreenhouseRestorationState.Unrestored"/>.
/// A restauração é uma operação de domínio, sem UI, cheat, loja, Centro Comunitário ou Joja;
/// o mapa e a arte continuam sendo dependências do proprietário.
/// </summary>
internal sealed record GreenhouseState
{
    /// <summary>Estado inicial compartilhado, não restaurado.</summary>
    public static GreenhouseState Default { get; } = new();

    /// <summary>Estado explícito de restauração.</summary>
    public GreenhouseRestorationState Restoration { get; init; } = GreenhouseRestorationState.Unrestored;

    /// <summary>Indica se a estufa já foi restaurada.</summary>
    public bool IsRestored => Restoration == GreenhouseRestorationState.Restored;

    /// <summary>Cria um estado novo não restaurado.</summary>
    public static GreenhouseState CreateUnrestored() => new();

    /// <summary>
    /// Migra saves anteriores ao campo de restauração. Antes do gate, a Estufa já era
    /// acessível pelo portal; mantê-la restaurada evita bloquear progresso legado.
    /// Jogos novos continuam usando <see cref="CreateUnrestored"/>.
    /// </summary>
    public static GreenhouseState FromLegacySave() => CreateUnrestored().Unlock();

    /// <summary>
    /// Executa a operação de domínio de restauração. É idempotente e não é liberada pela UI
    /// normal de gameplay; no runtime atual somente o sandbox de desenvolvimento e saves
    /// legados podem restaurá-la explicitamente.
    /// </summary>
    public GreenhouseState Unlock()
    {
        if (IsRestored) return this;
        return this with { Restoration = GreenhouseRestorationState.Restored };
    }

    /// <summary>Captura o DTO versionado sem criar um arquivo de save separado.</summary>
    public GreenhouseSaveData CaptureState() => new()
    {
        AreaId = GreenhouseDefinition.AreaId,
        Version = GreenhouseSaveData.CurrentVersion,
        Restoration = Restoration,
    };

    /// <summary>
    /// Valida o DTO inteiro antes de construir um estado substituto. Qualquer divergência
    /// de área, versão ou estado explícito é rejeitada.
    /// </summary>
    public static GreenhouseState FromSaveData(GreenhouseSaveData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        data.Validate();
        return new GreenhouseState { Restoration = data.Restoration };
    }
}
