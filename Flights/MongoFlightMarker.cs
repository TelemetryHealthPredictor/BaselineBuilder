using BaselineBuilderNew.Flights.Abstractions;
using Microsoft.Extensions.Logging;
using MongoLib;

namespace BaselineBuilderNew.Flights
{
    internal class MongoFlightMarker : IFlightMarker
    {
        private readonly ITelemetryWriter _writer;
        private readonly ILogger<MongoFlightMarker> _logger;

        public MongoFlightMarker(ITelemetryWriter writer, ILogger<MongoFlightMarker> logger)
        {
            _writer = writer;
            _logger = logger;
        }

        public async Task MarkUsedAsync(IReadOnlyCollection<long> flightIds, CancellationToken ct)
        {
            int expected = flightIds.Distinct().Count();
            long found = await _writer.SetUsedForBaselineAsync(flightIds, ct);

            if (found != expected)
            {
                _logger.LogWarning(
                    "Marked {Found} of {Expected} flights as used for the baseline; the others aren't in the database.",
                    found, expected);
            }
        }
    }
}
