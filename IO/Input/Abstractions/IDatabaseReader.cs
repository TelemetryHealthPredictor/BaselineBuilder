using System;
using System.Collections.Generic;
using System.Text;
using MongoLib;
using MongoLib.Documents;
using ParameterDataLib;

namespace BaselineBuilderNew.IO.Input.Abstractions
{
    internal interface IDatabaseReader
    {
        public Task InitAsync();

        public IAsyncEnumerable<TelemetrySample> ReadParameterSamplesAsync(FlightDocument flight, string parameter);

        public int GetTHPFieldCount();

        public FieldCatalogDocument[] GetTHPFields();

        public Task<FlightDocument[]> GetFlightsAsync(int amount);

        public Task<IReadOnlyList<ParameterData[]>> GetInitialPacketsAsync(FlightDocument flight);

        public Task<IReadOnlyList<ParameterData[]>> GetNextPacketsAsync();
    }
}
