using BaselineBuilderNew.Data.BaselineData;
using BaselineBuilderNew.IO.Input.Abstractions;
using MongoLib;
using MongoLib.Documents;

namespace BaselineBuilderNew.Noise
{
    /// <summary>Loads one parameter's readings in one flight.</summary>
    internal class ReadingsLoader
    {
        private readonly ITelemetrySource _source;

        public ReadingsLoader(ITelemetrySource source)
        {
            _source = source;
        }

        /// <returns>
        /// The parameter's finite readings in time order. May be empty, or too short to grade, when the parameter
        /// wasn't recorded in this flight; the caller decides what that means.
        /// </returns>
        public async Task<Reading[]> LoadAsync(string parameter, FlightDocument flight)
        {
            List<Reading> readings = [];

            await foreach (TelemetrySample sample in _source.ReadParameterSamplesAsync(flight, parameter))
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
