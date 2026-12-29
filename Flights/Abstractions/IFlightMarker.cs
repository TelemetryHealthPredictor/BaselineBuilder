namespace BaselineBuilderNew.Flights.Abstractions
{
    internal interface IFlightMarker
    {
        Task MarkUsedAsync(IReadOnlyCollection<long> flightIds, CancellationToken ct);
    }
}
