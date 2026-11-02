namespace CCChaos.Engine.Persistence;

public enum SaveLoadStatus
{
    Loaded,
    Missing,
    Invalid,
    UnsupportedVersion,
    IoError,
}

/// <summary>Falhas esperadas não substituem a sessão atual; Value só existe quando Status é Loaded.</summary>
public sealed record SaveLoadResult<T>(SaveLoadStatus Status, T? Value = null, string? Error = null) where T : class;

public readonly record struct SaveWriteResult(bool Succeeded, string? Error = null);
