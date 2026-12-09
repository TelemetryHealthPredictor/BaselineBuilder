using BaselineBuilderNew.Flights.Abstractions;
using MongoLib;

namespace BaselineBuilderNew.Flights
{
    /// <summary>Sets UsedForBaseline on the flights in MongoDB.</summary>
    internal class MongoFlightMarker : IFlightMarker
    {
        private readonly ITelemetryWriter _writer;

        public MongoFlightMarker(ITelemetryWriter writer)
        {
            _writer = writer;
        }

        public async Task MarkUsedAsync(IReadOnlyCollection<long> flightIds, CancellationToken ct)
        {
            int expected = flightIds.Distinct().Count();
            long found = await _writer.SetUsedForBaselineAsync(flightIds, ct);

            // A flight that was deleted from the database after it was added to the baseline
            if (found != expected)
            {
                Console.WriteLine(
                    $"[MongoFlightMarker] Warning: marked {found} of {expected} flights as used for the baseline; " +
                    "the others aren't in the database.");
            }
        }
    }
}
