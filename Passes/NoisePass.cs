using BaselineBuilderNew.Data.BaselineData;
using BaselineBuilderNew.Data.ResultObjects;
using BaselineBuilderNew.Noise;
using BaselineBuilderNew.Passes.Abstractions;
using BaselineBuilderNew.Passes.PassModels;
using MathNet.Numerics.LinearAlgebra;
using MongoLib.Documents;
using ThpUtils.Naming;

namespace BaselineBuilderNew.Passes
{
    /// <summary>
    /// Pass 1: adds the new flights to the saved grid sums and fits R and Qc per parameter from the totals.
    /// Each parameter has its own scalar filter, so each one is fitted separately.
    /// </summary>
    internal sealed class NoisePass : IBaselinePass<NoiseInput, NoiseOutput>
    {
        // Limits how many parameters' readings are in memory at once
        private const int MaxParallelParameters = 4;

        private readonly ReadingsLoader _loader;
        private readonly NoiseGridCalculator _calculator;

        private readonly string[] _parameterNames;
        private readonly IReadOnlySet<string> _circularParameters;

        public NoisePass(ReadingsLoader loader, NoiseGridCalculator calculator, NamingData namingData)
        {
            _loader = loader;
            _calculator = calculator;
            _parameterNames = namingData.ParameterNames;
            _circularParameters = namingData.CircularParameters;
        }

        public async Task<NoiseOutput> RunAsync(IReadOnlyList<FlightDocument> newFlights, NoiseInput input, CancellationToken ct)
        {
            _calculator.LoadState(input.State);

            // Filled in by the parameter tasks below; each task only writes its own index of every array.
            // Throws on a repeated flight ID, which would otherwise be added twice.
            Dictionary<long, bool[]> isVaryingByFlight = newFlights.ToDictionary(
                flight => flight.FlightId,
                _ => new bool[_parameterNames.Length]);

            ParallelOptions options = new()
            {
                MaxDegreeOfParallelism = MaxParallelParameters,
                CancellationToken = ct
            };

            await Parallel.ForEachAsync(Enumerable.Range(0, _parameterNames.Length), options, async (paramIndex, token) =>
            {
                string parameter = _parameterNames[paramIndex];
                bool isCircular = _circularParameters.Contains(parameter);

                // One parameter's flights are added one at a time, as NoiseGridCalculator requires
                foreach (FlightDocument flight in newFlights)
                {
                    token.ThrowIfCancellationRequested();

                    Reading[] readings = await _loader.LoadAsync(parameter, flight);
                    isVaryingByFlight[flight.FlightId][paramIndex] = _calculator.AddFlight(paramIndex, readings, isCircular);
                }
            });

            NoiseFit[] fits = _calculator.GetResult();

            LogSearchLimits(fits);
            LogFewestVaryingFlights();

            NoiseResult noise = new()
            {
                R0 = new R0Result
                {
                    R0DiagonalVector = Vector<double>.Build.DenseOfEnumerable(fits.Select(fit => fit.R))
                },
                Qc = new QcResult
                {
                    QcVector = Vector<double>.Build.DenseOfEnumerable(fits.Select(fit => fit.Qc))
                },
                VaryingParameters = new VaryingParameters(isVaryingByFlight)
            };

            return new NoiseOutput(noise, _calculator.ExportState());
        }

        private void LogSearchLimits(NoiseFit[] fits)
        {
            for (int i = 0; i < fits.Length; i++)
            {
                NoiseFit noise = fits[i];

                if (noise.IsAtSearchLimit)
                {
                    Console.WriteLine(
                        $"[NoisePass] Warning: the best Qc/R for '{_parameterNames[i]}' is at the edge of the grid " +
                        $"({noise.Qc / noise.R:G1}). R = {noise.R:G4}, Qc = {noise.Qc:G4}.");
                }
            }
        }

        /// <summary>The fewer flights a parameter varies in, the less reliable its values are, especially h.</summary>
        private void LogFewestVaryingFlights()
        {
            IReadOnlyList<int> counts = _calculator.VaryingFlightCounts;
            int fewest = counts.Min();
            IEnumerable<string> names = _parameterNames.Where((_, i) => counts[i] == fewest);

            Console.WriteLine(
                $"[NoisePass] Fewest baseline flights a parameter varies in: {fewest} ({string.Join(", ", names)}).");
        }
    }
}
