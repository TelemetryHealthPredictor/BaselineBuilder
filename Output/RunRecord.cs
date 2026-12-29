namespace BaselineBuilderNew.Output
{
    internal sealed record RunRecord(int Version, DateTime StartedAt, IReadOnlyList<long> FlightIds, int PreviousVersion);
}
