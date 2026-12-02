using BaselineBuilderNew.Data.BaselineData;
using BaselineBuilderNew.IO.Input.Abstractions;
using MongoLib;
using MongoLib.Documents;

namespace BaselineBuilderNew.KalmanFilterBaseline.Implementations
{
    /// <summary>Loads one parameter's readings, separately for each flight.</summary>
    internal class ReadingsLoader
    {
        // The first reading only starts the filter, so there must be a second one to score
        private const int MinReadings = 2;

        private readonly IDatabaseReader _reader;

        public ReadingsLoader(IDatabaseReader reader)
        {
            _reader = reader;
        }

        public async Task<FlightReadings[]> LoadAsync(string parameter, FlightDocument[] flights)
        {
            List<FlightReadings> result = [];

            foreach (FlightDocument flight in flights)
            {
                Reading[] readings = await LoadFlightAsync(parameter, flight);

                if (readings.Length >= MinReadings)
                {
                    result.Add(new FlightReadings(flight.Id, readings));
                }
            }

            if (result.Count == 0)
            {
                throw new InvalidOperationException($"'{parameter}' doesn't have enough readings in any flight.");
            }

            return [.. result];
        }

        private async Task<Reading[]> LoadFlightAsync(string parameter, FlightDocument flight)
        {
            List<Reading> readings = [];

            await foreach (TelemetrySample sample in _reader.ReadParameterSamplesAsync(flight, parameter))
            {
                if (!double.IsFinite(sample.Value))
                {
                    continue;
                }

                ulong timestampMs = (ulong)new DateTimeOffset(sample.Timestamp).ToUnixTimeMilliseconds();

                readings.Add(new Reading(sample.Value, timestampMs));
            }

            return [.. readings];
        }
    }
}
