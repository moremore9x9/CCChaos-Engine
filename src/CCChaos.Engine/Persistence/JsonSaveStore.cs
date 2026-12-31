using System.Buffers;
using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CCChaos.Engine.Persistence;

/// <summary>Medições síncronas por operação. Zero indica etapa não alcançada.</summary>
public readonly record struct SaveWriteMetrics(long Bytes, TimeSpan Serialize, TimeSpan Flush, TimeSpan Publish);

internal enum SaveWritePhase { OpenTemporary, Serialize, Flush, Publish }

/// <summary>
/// Um slot JSON versionado. Possui streams/temporários, sem capturar estado de jogo ou escolher diretório de plataforma.
/// Operações síncronas, fora do caminho estável por frame; pressupõe um escritor e renomeação atômica no filesystem local.
/// </summary>
public sealed class JsonSaveStore<T> where T : class
{
    private readonly int _version;
    private readonly long _maxFileBytes;
    private readonly JsonSerializerOptions _options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        AllowDuplicateProperties = false,
        WriteIndented = true,
    };

    public string FilePath { get; }

    public JsonSaveStore(IStorageLocation location, string fileName, int version, long maxFileBytes = 1024 * 1024)
    {
        ArgumentNullException.ThrowIfNull(location);
        ArgumentException.ThrowIfNullOrWhiteSpace(location.DirectoryPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        if (!Path.IsPathFullyQualified(location.DirectoryPath)) throw new ArgumentException("O diretório de saves deve ser absoluto.", nameof(location));
        if (fileName is "." or ".." || Path.GetFileName(fileName) != fileName || fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            throw new ArgumentException("O nome do slot deve ser um arquivo sem diretórios.", nameof(fileName));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(version);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxFileBytes);
        FilePath = Path.Combine(Path.GetFullPath(location.DirectoryPath), fileName);
        _version = version;
        _maxFileBytes = maxFileBytes;
    }

    /// <summary>Lê sem criar diretórios ou alterar arquivos, inclusive versões antigas/desconhecidas e dados inválidos.</summary>
    public SaveLoadResult<T> Load()
    {
        byte[]? buffer = null;
        try
        {
            using var stream = new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            long length = stream.Length;
            if (length > _maxFileBytes || length > Array.MaxLength)
                return new(SaveLoadStatus.Invalid, Error: "Save excede o limite de tamanho.");
            buffer = ArrayPool<byte>.Shared.Rent((int)length);
            Memory<byte> json = buffer.AsMemory(0, (int)length);
            stream.ReadExactly(json.Span);
            if (stream.ReadByte() >= 0)
                return new(SaveLoadStatus.Invalid, Error: "O save mudou de tamanho durante a leitura.");
            if (json.Span.StartsWith("\uFEFF"u8)) json = json[3..];
            using JsonDocument document = JsonDocument.Parse(json, new JsonDocumentOptions { AllowDuplicateProperties = false });
            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return new(SaveLoadStatus.Invalid, Error: "Envelope de save inválido.");
            int versionFields = 0;
            foreach (JsonProperty property in root.EnumerateObject()) if (property.Name == "version") versionFields++;
            if (versionFields != 1 || !root.TryGetProperty("version", out JsonElement version)
                || version.ValueKind != JsonValueKind.Number || !version.TryGetInt32(out int number))
                return new(SaveLoadStatus.Invalid, Error: "Versão do save ausente ou inválida.");
            if (number != _version) return new(SaveLoadStatus.UnsupportedVersion, Error: $"Versão {number} não suportada; esperada {_version}.");
            int dataFields = 0;
            foreach (JsonProperty property in root.EnumerateObject())
            {
                if (property.Name == "data") dataFields++;
                else if (property.Name != "version") return new(SaveLoadStatus.Invalid, Error: "Campo desconhecido no envelope do save.");
            }
            if (dataFields != 1) return new(SaveLoadStatus.Invalid, Error: "Dados do save ausentes ou duplicados.");
            T? data = root.GetProperty("data").Deserialize<T>(_options);
            return data is null ? new(SaveLoadStatus.Invalid, Error: "Dados do save nulos.") : new(SaveLoadStatus.Loaded, data);
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            return new(SaveLoadStatus.Missing);
        }
        catch (Exception exception) when (exception is JsonException or ArgumentException or OverflowException)
        {
            return new(SaveLoadStatus.Invalid, Error: $"Save inválido '{FilePath}': {exception.Message}");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return new(SaveLoadStatus.IoError, Error: $"Falha ao ler '{FilePath}': {exception.Message}");
        }
        finally
        {
            if (buffer is not null) ArrayPool<byte>.Shared.Return(buffer, clearArray: true);
        }
    }

    /// <summary>
    /// Publica só após serializar/flush/fechar o temporário no mesmo diretório. Preserva o slot em falhas anteriores à publicação.
    /// Não garante durabilidade contra falta de energia; não apaga temporários órfãos de outras execuções.
    /// </summary>
    public SaveWriteResult Save(T data) => Save(data, out _);

    public SaveWriteResult Save(T data, out SaveWriteMetrics metrics) => Save(data, out metrics, null);

    internal SaveWriteResult Save(T data, out SaveWriteMetrics metrics, Action<SaveWritePhase>? beforePhase)
    {
        metrics = default;
        ArgumentNullException.ThrowIfNull(data);
        string directory = Path.GetDirectoryName(FilePath)!;
        string temporary = Path.Combine(directory, "." + Path.GetFileName(FilePath) + "." + Guid.NewGuid().ToString("N") + ".tmp");
        bool ownsTemporary = false;
        long serializeStarted = 0;
        try
        {
            Directory.CreateDirectory(directory);
            beforePhase?.Invoke(SaveWritePhase.OpenTemporary);
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                ownsTemporary = true;
                serializeStarted = Stopwatch.GetTimestamp();
                beforePhase?.Invoke(SaveWritePhase.Serialize);
                try
                {
                    using var bounded = new BoundedWriteStream(stream, _maxFileBytes);
                    using (var writer = new Utf8JsonWriter(bounded, new JsonWriterOptions { Indented = true }))
                    {
                        writer.WriteStartObject();
                        writer.WriteNumber("version", _version);
                        writer.WritePropertyName("data");
                        JsonSerializer.Serialize(writer, data, _options);
                        writer.WriteEndObject();
                    }
                    metrics = new(stream.Length, Stopwatch.GetElapsedTime(serializeStarted), default, default);
                }
                catch (SaveSizeLimitExceededException exceeded)
                {
                    metrics = new(exceeded.AttemptedBytes, Stopwatch.GetElapsedTime(serializeStarted), default, default);
                    return new(false, "Save excede o limite de tamanho.");
                }
                long started = Stopwatch.GetTimestamp();
                try
                {
                    beforePhase?.Invoke(SaveWritePhase.Flush);
                    stream.Flush(flushToDisk: true);
                }
                finally { metrics = metrics with { Flush = Stopwatch.GetElapsedTime(started) }; }
            }
            long publishStarted = Stopwatch.GetTimestamp();
            try
            {
                beforePhase?.Invoke(SaveWritePhase.Publish);
                File.Move(temporary, FilePath, overwrite: true);
                ownsTemporary = false;
                return new(true);
            }
            finally { metrics = metrics with { Publish = Stopwatch.GetElapsedTime(publishStarted) }; }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return new(false, $"Falha ao gravar '{FilePath}': {exception.Message}");
        }
        finally
        {
            try { if (ownsTemporary) File.Delete(temporary); }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // Uma falha de limpeza não deve ocultar o erro original nem tocar no slot publicado.
            }
        }
    }

    /// <summary>
    /// Stream de escrita que rejeita bytes além do limite antes de alcançar o arquivo temporário.
    /// Não possui nem descarta o stream subjacente; o chamador mantém o flush e a publicação atômicos.
    /// </summary>
    private sealed class BoundedWriteStream : Stream
    {
        private readonly Stream _inner;
        private readonly long _limit;
        private long _written;

        public BoundedWriteStream(Stream inner, long limit)
        {
            _inner = inner;
            _limit = limit;
        }

        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => _written;
        public override long Position { get => _written; set => throw new NotSupportedException(); }

        public override void Flush() => _inner.Flush();
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) =>
            Write(buffer.AsSpan(offset, count));

        public override void Write(ReadOnlySpan<byte> buffer)
        {
            if (buffer.Length == 0) return;
            long attempted = checked(_written + buffer.Length);
            if (attempted > _limit)
                throw new SaveSizeLimitExceededException(attempted);
            _inner.Write(buffer);
            _written = attempted;
        }
    }

    private sealed class SaveSizeLimitExceededException(long attemptedBytes) : Exception
    {
        public long AttemptedBytes { get; } = attemptedBytes;
    }
}
