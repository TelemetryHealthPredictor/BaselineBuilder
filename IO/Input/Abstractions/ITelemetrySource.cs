using MongoLib;
using MongoLib.Documents;
using ParameterDataLib;

namespace BaselineBuilderNew.IO.Input.Abstractions
{
    /// <summary>Reads a flight's telemetry: whole packets for the pipelines, or one parameter's samples for the noise fit.</summary>
    internal interface ITelemetrySource
    {
        /// <summary>
        /// Starts reading the flight's packets and returns the first batch.
        /// Keeps the reading position, so only one flight can be read this way at a time.
        /// </summary>
        Task<IReadOnlyList<ParameterData[]>> GetInitialPacketsAsync(FlightDocument flight);

        /// <summary>The next batch of the flight started by <see cref="GetInitialPacketsAsync"/>; empty once the flight has been read.</summary>
        Task<IReadOnlyList<ParameterData[]>> GetNextPacketsAsync();

        /// <summary>All samples of one parameter in the flight, in time order. Safe to call in parallel.</summary>
        IAsyncEnumerable<TelemetrySample> ReadParameterSamplesAsync(FlightDocument flight, string parameter);
    }
}
