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
/// Estado imutável da estufa. O padrão do jogo e dos carregamentos normais é
/// <see cref="GreenhouseRestorationState.Restored"/>, autorizado pelo proprietário para que a
/// entrada pela porta e as regras internas funcionem em jogo novo e em saves existentes.
/// <see cref="GreenhouseRestorationState.Unrestored"/> permanece como estado técnico explícito
/// de domínio/fixtures; não há narrativa nem fluxo de restauração definidos. A restauração
/// é uma operação de domínio, sem UI, cheat ou loja; o mapa e a arte continuam sendo
/// dependências do proprietário.
/// </summary>
internal sealed record GreenhouseState
{
    /// <summary>Estado padrão acessível e funcional, usado por jogos novos e carregamentos.</summary>
    public static GreenhouseState Default { get; } = CreateRestored();

    /// <summary>Estado explícito de restauração.</summary>
    public GreenhouseRestorationState Restoration { get; init; } = GreenhouseRestorationState.Unrestored;

    /// <summary>Indica se a estufa já foi restaurada.</summary>
    public bool IsRestored => Restoration == GreenhouseRestorationState.Restored;

    /// <summary>Cria um estado novo explicitamente não restaurado (fixture técnica de domínio).</summary>
    public static GreenhouseState CreateUnrestored() => new();

    /// <summary>Cria um estado restaurado e funcional.</summary>
    public static GreenhouseState CreateRestored() =>
        new() { Restoration = GreenhouseRestorationState.Restored };

    /// <summary>
    /// Migra saves anteriores ao campo de restauração. Antes do campo persistido a Estufa já
    /// era acessível pelo portal; mantê-la restaurada evita bloquear progresso legado.
    /// </summary>
    public static GreenhouseState FromLegacySave() => CreateRestored();

    /// <summary>
    /// Restaura o estado no fluxo normal de carregamento: saves sem o campo e estados
    /// Unrestored persistidos por builds anteriores são promovidos a Restored para que a
    /// entrada pela porta e as regras internas continuem acessíveis. Saves explícitos de
    /// teste continuam podendo usar <see cref="FromSaveData"/> para validar Unrestored.
    /// </summary>
    public static GreenhouseState FromNormalPlaySave(GreenhouseSaveData? data) =>
        data is null ? FromLegacySave() : FromSaveData(data).Unlock();

    /// <summary>
    /// Executa a operação de domínio de restauração. É idempotente; o runtime normal já inicia
    /// e carrega a estufa restaurada, enquanto <see cref="CreateUnrestored"/> permite exercitar
    /// explicitamente o gate técnico em testes de domínio e capturas.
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
