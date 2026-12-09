using BaselineBuilderNew.Flights.Abstractions;
using BaselineBuilderNew.IO.Input.Abstractions;
using BaselineBuilderNew.State.Model;
using MongoLib.Documents;

namespace BaselineBuilderNew.Flights
{
    internal sealed class NewValidFlightSelector : IFlightSelector
    {
        private readonly IFlightRepository _repository;

        public NewValidFlightSelector(IFlightRepository repository)
        {
            _repository = repository;
        }

        public async Task<IReadOnlyList<FlightDocument>> GetCandidatesAsync(CancellationToken ct)
        {
            return InAddingOrder(await _repository.GetValidUnusedFlightsAsync(ct));
        }

        public async Task<IReadOnlyList<FlightDocument>> GetFullRebuildFlightsAsync(CancellationToken ct)
        {
            return InAddingOrder(await _repository.GetAllValidFlightsAsync(ct));
        }

        public async Task<FlightSelection> SelectAsync(IReadOnlyList<FlightDocument> candidates, Manifest manifest, CancellationToken ct)
        {
            IReadOnlySet<long> inManifest = manifest.FlightIds();

            List<FlightDocument> newFlights = candidates.Where(flight => !inManifest.Contains(flight.FlightId)).ToList();
            List<long> inManifestButUnmarked = candidates
                .Where(flight => inManifest.Contains(flight.FlightId))
                .Select(flight => flight.FlightId)
                .ToList();

            IReadOnlyList<FlightDocument> marked = await _repository.GetValidUsedFlightsAsync(ct);
            List<long> markedButNotInManifest = marked
                .Select(flight => flight.FlightId)
                .Where(id => !inManifest.Contains(id))
                .ToList();

            return new FlightSelection(InAddingOrder(newFlights), inManifestButUnmarked, markedButNotInManifest);
        }

        // Mongo already sorts by start time; the flight ID breaks ties, so the order never depends on the database
        private static IReadOnlyList<FlightDocument> InAddingOrder(IEnumerable<FlightDocument> flights)
        {
            return flights.OrderBy(flight => flight.StartTime).ThenBy(flight => flight.FlightId).ToList();
        }
    }
}
