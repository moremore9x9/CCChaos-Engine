using CCChaos.Engine.World;

namespace CCChaos.Game;

internal static class DemoTemporalProgression
{
    public const string MarkerAreaId = "courtyard";
    public const long MarkerBoundaryTicks = 2 * TimeSpan.TicksPerHour;

    public static bool Reconcile(AreaWorldState areaState, long worldTicks)
    {
        ArgumentNullException.ThrowIfNull(areaState);
        if (worldTicks < 0)
            throw new ArgumentOutOfRangeException(nameof(worldTicks));
        if (areaState.LastProcessedWorldTicks > worldTicks)
            throw new InvalidDataException("O progresso temporal da área está à frente do clock do mundo.");
        if (!string.Equals(areaState.AreaId, MarkerAreaId, StringComparison.Ordinal)
            || worldTicks < MarkerBoundaryTicks
            || areaState.LastProcessedWorldTicks >= MarkerBoundaryTicks)
        {
            return false;
        }

        areaState.RecordTemporalProgress(MarkerBoundaryTicks);
        return true;
    }

    public static bool IsMarkerReached(AreaWorldState areaState) =>
        string.Equals(areaState.AreaId, MarkerAreaId, StringComparison.Ordinal)
        && areaState.LastProcessedWorldTicks >= MarkerBoundaryTicks;
}
