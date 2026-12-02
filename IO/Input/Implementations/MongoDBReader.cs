using System;
using System.Collections.Generic;
using System.Text;
using BaselineBuilderNew.IO.Input.Abstractions;
using MongoLib;
using MongoLib.Documents;
using ParameterDataLib;
using ParameterDataLib.Enums;

namespace BaselineBuilderNew.IO.Input.Implementations
{
    internal class MongoDBReader : IDatabaseReader
    {
        private const int BatchSizeInMinutes = 5;

        private readonly ITelemetryReader _reader;

        private IReadOnlyList<FieldCatalogDocument> _fieldCatalog = null!;


        private string? _currentFlightID;
        private DateTime _readPacketsUntil;


        public MongoDBReader(ITelemetryReader reader)
        {
            _reader = reader;
        }


        public async Task InitAsync()
        {
            _fieldCatalog = await _reader.GetFieldCatalogAsync();
        }

        // Keeps its position in local variables, so parallel callers can share this reader.
        public async IAsyncEnumerable<TelemetrySample> ReadParameterSamplesAsync(FlightDocument flight, string parameter)
        {
            TimeSpan batchDuration = TimeSpan.FromMinutes(BatchSizeInMinutes);

            for (DateTime from = flight.StartTime; from <= flight.EndTime; from += batchDuration)
            {
                IReadOnlyList<TelemetrySample> samples =
                    await _reader.GetSamplesAsync(flight.Id, parameter, from, from + batchDuration);

                foreach (TelemetrySample sample in samples)
                {
                    yield return sample;
                }
            }
        }

        public int GetTHPFieldCount()
        {
            return _fieldCatalog.Where(f => f.UsedForTHP).ToArray().Length;
        }

        public FieldCatalogDocument[] GetTHPFields()
        {
            return _fieldCatalog.Where(f => f.UsedForTHP).ToArray();
        }

        public async Task<FlightDocument[]> GetFlightsAsync(int amount)
        {
            FlightDocument[] flights = (await _reader.GetFlightsAsync()).ToArray();

            return [.. flights.Reverse().Take(amount)];
        }

        public async Task<IReadOnlyList<ParameterData[]>> GetInitialPacketsAsync(FlightDocument flight)
        {
            DateTime from = flight.StartTime;
            DateTime to = from + TimeSpan.FromMinutes(BatchSizeInMinutes);

            _currentFlightID = flight.Id;
            _readPacketsUntil = to;

            return await GetPacketsAsync(flight.Id, from, to);
        }

        public async Task<IReadOnlyList<ParameterData[]>> GetNextPacketsAsync()
        {
            if (_currentFlightID is null)
            {
                throw new NullReferenceException("GetInitialPackets must be called before GetNext...");
            }

            DateTime from = _readPacketsUntil;
            DateTime to = _readPacketsUntil + TimeSpan.FromMinutes(BatchSizeInMinutes);
            _readPacketsUntil += TimeSpan.FromMinutes(BatchSizeInMinutes);

            return await GetPacketsAsync(_currentFlightID, from, to);
        }

        private async Task<IReadOnlyList<ParameterData[]>> GetPacketsAsync(string flightID, DateTime from, DateTime to)
        {
            List<ParameterData[]> result = [];

            IReadOnlyList<TelemetryPacketDocument> packets = await _reader.GetPacketsAsync
            (
                flightID,
                from,
                to
            );

            foreach (TelemetryPacketDocument packet in packets)
            {
                ParameterData[] batch = new ParameterData[packet.Values.Length];

                for (int i = 0; i < packet.Values.Length; i++)
                {
                    string name = packet.Fields[i];
                    double value = packet.Values[i];
                    ulong timestampMS = (ulong)new DateTimeOffset(packet.Timestamp).ToUnixTimeMilliseconds();

                    batch[i] = new ParameterData
                    {
                        Name = name,
                        Value = value,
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
