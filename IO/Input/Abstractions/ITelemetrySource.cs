using MongoLib;
using MongoLib.Documents;
using ParameterDataLib;

namespace BaselineBuilderNew.IO.Input.Abstractions
{
    internal interface ITelemetrySource
    {
        Task<IReadOnlyList<ParameterData[]>> GetInitialPacketsAsync(FlightDocument flight);

        Task<IReadOnlyList<ParameterData[]>> GetNextPacketsAsync();

        IAsyncEnumerable<TelemetrySample> ReadParameterSamplesAsync(FlightDocument flight, string parameter);
    }
}
