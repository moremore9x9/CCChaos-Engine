namespace CCChaos.Engine.Persistence;

/// <summary>Diretório absoluto fornecido pela plataforma; Android poderá usar seu diretório privado de arquivos.</summary>
public interface IStorageLocation
{
    string DirectoryPath { get; }
}
