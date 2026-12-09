namespace BaselineBuilderNew.Output
{
    /// <summary>What one run added: written as State\Runs\run-&lt;version&gt;.json before anything is overwritten.</summary>
    /// <param name="FlightIds">The flights whose data this run added to the totals.</param>
    internal sealed record RunRecord(int Version, DateTime StartedAt, IReadOnlyList<long> FlightIds, int PreviousVersion);
}
