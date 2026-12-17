namespace CCChaos.Game.Farming.Greenhouse;

/// <summary>
/// DTO versionado da estufa, pronto para ser embutido no save principal em etapa posterior.
/// Não é um arquivo de save separado nem autoriza integração global nesta camada.
/// </summary>
internal sealed record GreenhouseSaveData
{
    /// <summary>Versão atual do schema persistido.</summary>
    public const int CurrentVersion = 1;

    /// <summary>Área interna persistente, obrigatoriamente <see cref="GreenhouseDefinition.AreaId"/>.</summary>
    public required string AreaId { get; init; }

    /// <summary>Versão do schema usada pelo DTO.</summary>
    public required int Version { get; init; }

    /// <summary>Estado explícito de restauração.</summary>
    public required GreenhouseRestorationState Restoration { get; init; }

    /// <summary>Cria o DTO inicial de uma estufa ainda não restaurada.</summary>
    public static GreenhouseSaveData CreateUnrestored() => new()
    {
        AreaId = GreenhouseDefinition.AreaId,
        Version = CurrentVersion,
        Restoration = GreenhouseRestorationState.Unrestored,
    };

    /// <summary>
    /// Valida área, versão e estado antes de qualquer restauração. Versões futuras ou
    /// desconhecidas são rejeitadas até que exista uma migração explícita.
    /// </summary>
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(AreaId)
            || !string.Equals(AreaId, GreenhouseDefinition.AreaId, StringComparison.Ordinal))
            throw new InvalidDataException(
                $"O save da estufa deve usar a área '{GreenhouseDefinition.AreaId}'.");

        if (Version <= 0)
            throw new InvalidDataException("A versão do save da estufa deve ser positiva.");
        if (Version != CurrentVersion)
            throw new InvalidDataException(
                $"A versão {Version} do save da estufa não é suportada; a atual é {CurrentVersion}.");

        if (!Enum.IsDefined(Restoration))
            throw new InvalidDataException(
                $"O estado salvo da estufa é inválido: {(int)Restoration}.");
    }
}
