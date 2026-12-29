using BaselineBuilderNew.Data.BaselineData;
using BaselineBuilderNew.Data.ResultObjects;
using BaselineBuilderNew.Noise;
using BaselineBuilderNew.Passes.Abstractions;
using BaselineBuilderNew.Passes.PassModels;
using MathNet.Numerics.LinearAlgebra;
using Microsoft.Extensions.Logging;
using MongoLib.Documents;
using ThpUtils.Naming;

namespace BaselineBuilderNew.Passes
{
    internal sealed class NoisePass : IBaselinePass<NoiseInput, NoiseOutput>
    {
        private const int MaxParallelParameters = 4;

        private readonly ReadingsLoader _loader;
        private readonly NoiseGridCalculator _calculator;

        private readonly string[] _parameterNames;
        private readonly IReadOnlySet<string> _circularParameters;
        private readonly ILogger<NoisePass> _logger;

        public NoisePass
        (
            ReadingsLoader loader,
            NoiseGridCalculator calculator,
            NamingData namingData,
            ILogger<NoisePass> logger
        )
        {
            _loader = loader;
            _calculator = calculator;
            _parameterNames = namingData.ParameterNames;
            _circularParameters = namingData.WrapAroundParameters;
            _logger = logger;
        }

        public async Task<NoiseOutput> RunAsync(IReadOnlyList<FlightDocument> newFlights, NoiseInput input, CancellationToken ct)
        {
            _calculator.LoadState(input.State);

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
                    _logger.LogWarning(
                        "The best Qc/R for '{Parameter}' is at the edge of the grid ({Ratio:G1}). R = {R:G4}, Qc = {Qc:G4}.",
                        _parameterNames[i], noise.Qc / noise.R, noise.R, noise.Qc);
                }
            }
        }

        private void LogFewestVaryingFlights()
        {
            IReadOnlyList<int> counts = _calculator.VaryingFlightCounts;
            int fewest = counts.Min();
            IEnumerable<string> names = _parameterNames.Where((_, i) => counts[i] == fewest);

            _logger.LogInformation(
                "Fewest baseline flights a parameter varies in: {Fewest} ({Parameters}).",
                fewest, string.Join(", ", names));
        }
    }
}
