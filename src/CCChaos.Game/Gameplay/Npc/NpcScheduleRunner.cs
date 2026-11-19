using CCChaos.Game.Calendar;

namespace CCChaos.Game;

/// <summary>
/// Cursor de agenda de um NPC. Mantém o dia selecionado e a última partida aplicada;
/// um update grande devolve todas as entradas vencidas na ordem, sem perder eventos.
/// </summary>
internal sealed class NpcScheduleRunner
{
    private static readonly NpcScheduleEntry[] NoEntries = [];

    private readonly string _npcId;
    private readonly NpcScheduleCatalog _catalog;
    private long _dayIndex = -1;
    private NpcScheduleSelection _selection;
    private int _appliedIndex = -1;
    private int _firedCount;

    public string NpcId => _npcId;
    public long DayIndex => _dayIndex;
    public NpcScheduleSelection Selection => _selection;
    public int AppliedIndex => _appliedIndex;
    public int FiredCount => _firedCount;
    public NpcScheduleEntry? CurrentEntry => _appliedIndex >= 0
        ? _selection.Day.Entries[_appliedIndex]
        : null;

    public NpcScheduleRunner(string npcId, NpcScheduleCatalog catalog)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(npcId);
        ArgumentNullException.ThrowIfNull(catalog);
        _npcId = npcId;
        _catalog = catalog;
    }

    /// <summary>
    /// Seleciona a agenda do dia e posiciona o cursor no último compromisso já vencido sem
    /// disparar movimento. É usado ao restaurar um save: o estado salvo continua sendo a
    /// autoridade da posição, e apenas partidas futuras voltam a ser eventos.
    /// </summary>
    public NpcScheduleEntry? Initialize(long worldTicks)
    {
        SelectDay(worldTicks);
        long intraday = GameCalendar.TicksIntoDay(worldTicks);
        IReadOnlyList<NpcScheduleEntry> entries = _selection.Day.Entries;
        int lastDue = -1;
        for (int index = 0; index < entries.Count; index++)
        {
            if (entries[index].DepartureTicks > intraday) break;
            lastDue = index;
        }
        _appliedIndex = lastDue;
        _firedCount = lastDue + 1;
        return lastDue >= 0 ? entries[lastDue] : null;
    }

    /// <summary>
    /// Reinicia o cursor para o início de um novo dia e devolve as entradas já vencidas no
    /// instante informado. O chamador usa a última para definir a presença inicial.
    /// </summary>
    public IReadOnlyList<NpcScheduleEntry> Restart(long worldTicks)
    {
        _dayIndex = -1;
        _appliedIndex = -1;
        _firedCount = 0;
        return Advance(worldTicks);
    }

    /// <summary>
    /// Seleciona a agenda do dia quando necessário e devolve somente as entradas cuja partida
    /// foi atravessada desde a chamada anterior. O índice avança mesmo quando várias partidas
    /// vencem no mesmo update.
    /// </summary>
    public IReadOnlyList<NpcScheduleEntry> Advance(long worldTicks)
    {
        SelectDay(worldTicks);
        long intraday = GameCalendar.TicksIntoDay(worldTicks);
        IReadOnlyList<NpcScheduleEntry> entries = _selection.Day.Entries;
        int firstDue = _appliedIndex + 1;
        int dueCount = 0;
        for (int index = firstDue; index < entries.Count; index++)
        {
            if (entries[index].DepartureTicks > intraday) break;
            dueCount++;
        }
        if (dueCount == 0) return NoEntries;

        var due = new NpcScheduleEntry[dueCount];
        for (int offset = 0; offset < dueCount; offset++)
        {
            _appliedIndex = firstDue + offset;
            due[offset] = entries[_appliedIndex];
            _firedCount++;
        }
        return due;
    }

    private void SelectDay(long worldTicks)
    {
        long dayIndex = GameCalendar.DayIndex(worldTicks);
        if (dayIndex == _dayIndex) return;
        _dayIndex = dayIndex;
        _selection = _catalog.Get(_npcId).Select(GameDate.FromDayIndex(dayIndex));
        _appliedIndex = -1;
    }
}
