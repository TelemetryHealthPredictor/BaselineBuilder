using BaselineBuilderNew.IO.Input.Abstractions;
using MongoLib;
using MongoLib.Documents;
using ParameterDataLib;
using ParameterDataLib.Enums;

namespace BaselineBuilderNew.IO.Input.Implementations
{
    /// <summary>
    /// Reads flights and telemetry from MongoDB through MongoLib.
    /// Registered once and resolved through each interface, because the packet reading position lives here.
    /// </summary>
    internal class MongoDBReader : IFlightRepository, ITelemetrySource
    {
        private const int BatchSizeInMinutes = 5;

        private readonly ITelemetryReader _reader;

        // Packet reading position of the flight started by GetInitialPacketsAsync
        private long? _currentFlightId;
        private DateTime _readPacketsUntil;

        public MongoDBReader(ITelemetryReader reader)
        {
            _reader = reader;
        }

        public async Task<IReadOnlyList<FlightDocument>> GetValidUnusedFlightsAsync(CancellationToken ct)
        {
            return await _reader.GetFlightsAsync(FlightValidity.Valid, usedForBaseline: false, ct);
        }

        public async Task<IReadOnlyList<FlightDocument>> GetValidUsedFlightsAsync(CancellationToken ct)
        {
            return await _reader.GetFlightsAsync(FlightValidity.Valid, usedForBaseline: true, ct);
        }

        public async Task<IReadOnlyList<FlightDocument>> GetAllValidFlightsAsync(CancellationToken ct)
        {
            return await _reader.GetFlightsAsync(FlightValidity.Valid, usedForBaseline: null, ct);
        }

        // Keeps its position in local variables, so parallel callers can share this reader.
        public async IAsyncEnumerable<TelemetrySample> ReadParameterSamplesAsync(FlightDocument flight, string parameter)
        {
            TimeSpan batchDuration = TimeSpan.FromMinutes(BatchSizeInMinutes);

            for (DateTime from = flight.StartTime; from <= flight.EndTime; from += batchDuration)
            {
                IReadOnlyList<TelemetrySample> samples =
                    await _reader.GetSamplesAsync(flight.FlightId, parameter, from, from + batchDuration);

                foreach (TelemetrySample sample in samples)
                {
                    yield return sample;
                }
            }
        }

        public async Task<IReadOnlyList<ParameterData[]>> GetInitialPacketsAsync(FlightDocument flight)
        {
            DateTime from = flight.StartTime;
            DateTime to = from + TimeSpan.FromMinutes(BatchSizeInMinutes);

            _currentFlightId = flight.FlightId;
            _readPacketsUntil = to;

            return await GetPacketsAsync(flight.FlightId, from, to);
        }

        public async Task<IReadOnlyList<ParameterData[]>> GetNextPacketsAsync()
        {
            if (_currentFlightId is not long flightId)
            {
                throw new InvalidOperationException($"{nameof(GetInitialPacketsAsync)} must be called first.");
            }

            DateTime from = _readPacketsUntil;
            DateTime to = from + TimeSpan.FromMinutes(BatchSizeInMinutes);
            _readPacketsUntil = to;

            return await GetPacketsAsync(flightId, from, to);
        }

        private async Task<IReadOnlyList<ParameterData[]>> GetPacketsAsync(long flightId, DateTime from, DateTime to)
        {
            IReadOnlyList<TelemetryPacketDocument> packets = await _reader.GetPacketsAsync(flightId, from, to);

            List<ParameterData[]> result = new(packets.Count);

            foreach (TelemetryPacketDocument packet in packets)
            {
                ulong timestampMS = (ulong)new DateTimeOffset(packet.Timestamp).ToUnixTimeMilliseconds();
                ParameterData[] batch = new ParameterData[packet.Values.Length];

                for (int i = 0; i < packet.Values.Length; i++)
                {
                    batch[i] = new ParameterData
                    {
                        Name = packet.Fields[i],
                        Value = packet.Values[i],
                        TimestampMS = timestampMS,
                        Units = TelemetryUnit.Unit
                    };
                }

                result.Add(batch);
            }

            return result;
        }
    }
}
