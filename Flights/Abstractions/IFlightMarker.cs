namespace BaselineBuilderNew.Flights.Abstractions
{
    /// <summary>Records in the database which flights the baseline now includes.</summary>
    internal interface IFlightMarker
    {
        Task MarkUsedAsync(IReadOnlyCollection<long> flightIds, CancellationToken ct);
    }
}
