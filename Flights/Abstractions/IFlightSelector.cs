using BaselineBuilderNew.State.Model;
using MongoLib.Documents;

namespace BaselineBuilderNew.Flights.Abstractions
{
    internal interface IFlightSelector
    {
        Task<IReadOnlyList<FlightDocument>> GetCandidatesAsync(CancellationToken ct);

        Task<IReadOnlyList<FlightDocument>> GetFullRebuildFlightsAsync(CancellationToken ct);

        Task<FlightSelection> SelectAsync(IReadOnlyList<FlightDocument> candidates, Manifest manifest, CancellationToken ct);
    }

    internal sealed record FlightSelection(
        IReadOnlyList<FlightDocument> NewFlights,
        IReadOnlyList<long> InManifestButUnmarked,
        IReadOnlyList<long> MarkedButNotInManifest);
}
