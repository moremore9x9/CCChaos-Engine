using CCChaos.Engine.Persistence;
using CCChaos.Game.Calendar;

namespace CCChaos.Game;

internal sealed class LocalProfiles
{
    internal sealed record Slot(string Id, string Directory);
    internal sealed record Summary(Slot Slot, PlayerProfile? Profile, GameDate? Date, SaveLoadStatus Status)
    {
        public long? WorldTicks { get; init; }
    }
    public sealed record Preferences(string Language)
    {
        public PlayerMenuPreferences? Menu { get; init; }
    }

    private const int MaximumProfiles = 96;
    private readonly string _root;
    private readonly bool _explicitSlot;
    private string ProfileRoot => Path.Combine(_root, "profiles");
    public bool CanArchive => !_explicitSlot;
    public LocalProfiles(string root, bool explicitSlot)
    {
        _root = new DesktopStorageLocation(root).DirectoryPath;
        _explicitSlot = explicitSlot;
    }

    public IReadOnlyList<Summary> List()
    {
        var entries = new List<Summary>();
        RequireSafePath(_root);
        AddIfPresent(new Slot("legacy", _root));
        if (!_explicitSlot)
        {
            RequireSafePath(ProfileRoot);
            if (Directory.Exists(ProfileRoot))
            {
                string[] directories = Directory.EnumerateDirectories(ProfileRoot).Take(MaximumProfiles + 1).ToArray();
                if (directories.Length > MaximumProfiles)
                    throw new IOException("Limite do catálogo excedido.");
                foreach (string directory in directories)
                {
                    string id = Path.GetFileName(directory);
                    if (IsProfileId(id)) AddIfPresent(new Slot(id, directory));
                }
            }
        }
        entries.Sort((left, right) => StringComparer.Ordinal.Compare(left.Slot.Id, right.Slot.Id));
        return entries;

        void AddIfPresent(Slot slot)
        {
            SaveLoadResult<DemoSaveData> result;
            try { result = Open(slot).Load(); }
            catch (IOException) { result = new(SaveLoadStatus.Invalid); }
            catch (UnauthorizedAccessException) { result = new(SaveLoadStatus.IoError); }
            if (result.Status == SaveLoadStatus.Missing) return;
            try
            {
                DemoSaveData? data = result.Value;
                data?.Profile?.Validate();
                GameDate? date = data is null ? null : GameDate.FromDayIndex(GameCalendar.DayIndex(data.WorldTime.WorldTicks));
                entries.Add(new Summary(slot, data?.Profile, date, result.Status)
                {
                    WorldTicks = data?.WorldTime.WorldTicks,
                });
            }
            catch (Exception exception) when (exception is ArgumentException or IOException or InvalidDataException or OverflowException)
            {
                entries.Add(new(slot, null, null, SaveLoadStatus.Invalid));
            }
        }
    }

    public Slot Allocate()
    {
        RequireSafePath(_root);
        if (_explicitSlot)
        {
            var slot = new Slot("legacy", _root);
            if (Attributes(Open(slot).FilePath) is not null)
                throw new IOException("Slot ocupado.");
            return slot;
        }

        RequireSafePath(ProfileRoot);
        if (Directory.Exists(ProfileRoot) && Directory.EnumerateDirectories(ProfileRoot).Take(MaximumProfiles).Count() >= MaximumProfiles)
            throw new IOException("Limite do catálogo atingido.");
        string id = Guid.NewGuid().ToString("N");
        string directory = Path.Combine(ProfileRoot, id);
        if (Attributes(directory) is not null) throw new IOException("Identificador já ocupado.");
        return new Slot(id, directory);
    }

    public JsonSaveStore<DemoSaveData> Open(Slot slot)
    {
        string expected = slot.Id == "legacy" ? _root :
            !_explicitSlot && IsProfileId(slot.Id) ? Path.Combine(ProfileRoot, slot.Id) :
            throw new IOException("Identificador de slot inválido.");
        if (!string.Equals(expected, slot.Directory, StringComparison.Ordinal))
            throw new IOException("Diretório de slot inválido.");
        RequireSafePath(expected);
        string file = Path.Combine(expected, "save.json");
        if (Attributes(file) is FileAttributes flags && (flags & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
            throw new IOException("Arquivo de slot inválido.");
        return new(new DesktopStorageLocation(expected), "save.json", 1);
    }

    public void Archive(Summary selected)
    {
        if (_explicitSlot) throw new IOException("Slot explícito não oferece arquivamento.");
        if (selected.Status != SaveLoadStatus.Loaded) throw new IOException("O slot não pode ser arquivado.");
        Slot slot = selected.Slot;
        JsonSaveStore<DemoSaveData> store = Open(slot);
        SaveLoadResult<DemoSaveData> result = store.Load();
        if (result.Status != SaveLoadStatus.Loaded) throw new IOException("O arquivo mudou ou está indisponível.");
        DemoSaveData candidate = result.Value!;
        candidate.Profile?.Validate();
        if (candidate.Profile != selected.Profile || candidate.WorldTime.WorldTicks != selected.WorldTicks)
            throw new IOException("O slot mudou após a leitura da lista.");
        string archive = Path.Combine(_root, "archive");
        RequireSafePath(archive);
        Directory.CreateDirectory(archive);
        File.Move(store.FilePath, Path.Combine(archive, $"{slot.Id}-{Guid.NewGuid():N}.json"), overwrite: false);
        if (slot.Id != "legacy")
        {
            // O arquivo já foi publicado no diretório de arquivo. Uma pasta com outros dados fica no lugar.
            try { Directory.Delete(slot.Directory, recursive: false); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    public Preferences? ReadPreferences(bool ignoreCorrupt)
    {
        SaveLoadResult<Preferences> result = PreferenceStore().Load();
        if (result.Status is SaveLoadStatus.Missing) return null;
        if (result.Value is { Language: "pt-BR" or "en" } value && (value.Menu?.IsValid ?? true)) return value;
        if (ignoreCorrupt) return null;
        throw new IOException("Preferência de idioma inválida.");
    }

    public bool SelectLanguage(string language)
    {
        if (language is not ("pt-BR" or "en")) return false;
        Preferences prior = ReadPreferences(ignoreCorrupt: true) ?? new(language);
        return SavePreferences(prior with { Language = language });
    }

    public bool SavePreferences(Preferences value) =>
        value.Language is "pt-BR" or "en" && (value.Menu?.IsValid ?? true)
        && PreferenceStore().Save(value).Succeeded;

    private JsonSaveStore<Preferences> PreferenceStore()
    {
        RequireSafePath(_root);
        string file = Path.Combine(_root, "title-options.json");
        if (Attributes(file) is FileAttributes flags && (flags & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
            throw new IOException("Arquivo de preferências inválido.");
        return new(new DesktopStorageLocation(_root), "title-options.json", version: 1, maxFileBytes: 4096);
    }

    private static bool IsProfileId(string value) => value.Length == 32
        && Guid.TryParseExact(value, "N", out _) && value.All(ch => ch is >= '0' and <= '9' or >= 'a' and <= 'f');

    private static void RequireSafePath(string path)
    {
        for (DirectoryInfo? component = new(path); component is not null; component = component.Parent)
        {
            if (Attributes(component.FullName) is FileAttributes flags
                && ((flags & FileAttributes.ReparsePoint) != 0 || (flags & FileAttributes.Directory) == 0))
                throw new IOException("O catálogo exige diretórios locais sem links.");
        }
    }

    private static FileAttributes? Attributes(string path)
    {
        try { return File.GetAttributes(path); }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
    }
}
