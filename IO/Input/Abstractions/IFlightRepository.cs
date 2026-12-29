using MongoLib.Documents;

namespace BaselineBuilderNew.IO.Input.Abstractions
{
    internal interface IFlightRepository
    {
        Task<IReadOnlyList<FlightDocument>> GetValidUnusedFlightsAsync(CancellationToken ct);

        Task<IReadOnlyList<FlightDocument>> GetValidUsedFlightsAsync(CancellationToken ct);

        Task<IReadOnlyList<FlightDocument>> GetAllValidFlightsAsync(CancellationToken ct);
    }
}
