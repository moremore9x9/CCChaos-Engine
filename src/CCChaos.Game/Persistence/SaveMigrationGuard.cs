namespace CCChaos.Game.Persistence;

/// <summary>
/// Prefixo de recuperação da migração de conteúdo da Fase 25. O arquivo ativo nunca é
/// sobrescrito por este mecanismo; a cópia é criada uma única vez antes do primeiro write.
/// </summary>
internal static class SaveMigrationGuard
{
    public const string RecoverySuffix = ".phase25-recovery";

    /// <summary>A ausência do marcador identifica um save legado reconhecido.</summary>
    public static bool IsLegacyRevision(string? contentRevision) => contentRevision is null;

    /// <summary>Revisões anteriores reconhecidas, reconciliadas na carga conforme os NPCs adicionados depois.</summary>
    public static bool IsPreviousRevision(string? contentRevision) =>
        string.Equals(contentRevision, DemoSaveData.PreviousContentRevision, StringComparison.Ordinal)
        || string.Equals(contentRevision, DemoSaveData.TravelerOnlyContentRevision, StringComparison.Ordinal)
        || string.Equals(contentRevision, DemoSaveData.EarlierContentRevision, StringComparison.Ordinal);

    /// <summary>Valida o marcador de conteúdo e a presença do bloco de baús no formato atual.</summary>
    public static void ValidateRevision(string? contentRevision, bool hasChests)
    {
        if (IsLegacyRevision(contentRevision)) return;
        if (!string.Equals(contentRevision, DemoSaveData.CurrentContentRevision, StringComparison.Ordinal)
            && !IsPreviousRevision(contentRevision))
            throw new InvalidDataException($"Revisão de conteúdo desconhecida: '{contentRevision}'.");
        if (!hasChests)
            throw new InvalidDataException("O save atual não contém o bloco obrigatório de baús.");
    }

    /// <summary>
    /// Preserva uma cópia do arquivo legado antes da primeira publicação. Se a cópia não puder
    /// ser criada, lança uma exceção e o chamador deve recusar a escrita migrada.
    /// </summary>
    public static void PrepareRecoveryCopy(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        if (!File.Exists(filePath)) return;
        string recovery = filePath + RecoverySuffix;
        if (File.Exists(recovery)) return;
        File.Copy(filePath, recovery, overwrite: false);
        if (!File.Exists(recovery))
            throw new IOException("A cópia de recuperação não foi criada.");
    }
}
