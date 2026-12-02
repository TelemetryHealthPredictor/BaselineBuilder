using BaselineBuilderNew.Config.Settings;
using BaselineBuilderNew.Data.BaselineData;
using BaselineBuilderNew.Data.ResultObjects;
using BaselineBuilderNew.IO.Input.Abstractions;
using BaselineBuilderNew.KalmanFilterBaseline.Abstractions;
using MathNet.Numerics.LinearAlgebra;
using Microsoft.Extensions.Options;
using MongoLib.Documents;
using ThpUtils.Naming;

namespace BaselineBuilderNew.KalmanFilterBaseline.Implementations
{
    /// <summary>
    /// Fits R and Qc for each parameter separately, because each one has its own scalar filter.
    /// Only the flights where the parameter varies are used.
    /// </summary>
    internal class NoiseCalculator : INoiseCalculator
    {
        /// <summary>One parameter's fit, and the flights that were used for it.</summary>
        private readonly record struct ParameterFit(NoiseFit Noise, HashSet<string> VaryingFlightIds);

        // h needs at least two flights, because it uses the standard deviation of the per-flight maximums
        private const int MinVaryingFlights = 2;

        // Limits how many parameters' readings are in memory at once
        private const int MaxParallelParameters = 4;

        private readonly IDatabaseReader _reader;
        private readonly ReadingsLoader _loader;
        private readonly MaximumLikelihoodFitter _fitter;

        private readonly string[] _parameterNames;
        private readonly IReadOnlySet<string> _circularParameters;
        private readonly int _requiredNumOfFlights;

        public NoiseCalculator
        (
            IDatabaseReader reader,
            ReadingsLoader loader,
            MaximumLikelihoodFitter fitter,
            NamingData namingData,
            IOptions<CalcSettings> calcSettings
        )
        {
            _reader = reader;
            _loader = loader;
            _fitter = fitter;
            _parameterNames = namingData.ParameterNames;
            _circularParameters = namingData.CircularParameters;
            _requiredNumOfFlights = calcSettings.Value.RequiredNumOfFlights;
        }

        public async Task<NoiseResult> CalculateNoise()
        {
            FlightDocument[] flights = await _reader.GetFlightsAsync(_requiredNumOfFlights);

            ParameterFit[] fits = await FitAllParametersAsync(flights);

            LogSearchLimits(fits);
            LogFewestVaryingFlights(fits, flights.Length);

            return CreateResult(fits, flights);
        }

        private async Task<ParameterFit[]> FitAllParametersAsync(FlightDocument[] flights)
        {
            // Each task only writes to its own index, so no lock is needed
            ParameterFit[] fits = new ParameterFit[_parameterNames.Length];
            ParallelOptions options = new() { MaxDegreeOfParallelism = MaxParallelParameters };

            await Parallel.ForEachAsync(Enumerable.Range(0, fits.Length), options, async (index, _) =>
            {
                fits[index] = await FitParameterAsync(_parameterNames[index], flights);
            });

            return fits;
        }

        private async Task<ParameterFit> FitParameterAsync(string parameter, FlightDocument[] flights)
        {
            FlightReadings[] allFlights = await _loader.LoadAsync(parameter, flights);

            // Each flight is checked separately, because each one starts a new filter
            FlightReadings[] varyingFlights = [.. allFlights.Where(flight => !IsConstant(flight.Readings))];

            EnsureEnoughVaryingFlights(parameter, varyingFlights.Length);

            NoiseFit noise = _fitter.Fit
            (
                [.. varyingFlights.Select(flight => flight.Readings)],
                _circularParameters.Contains(parameter)
            );

            return new ParameterFit(noise, [.. varyingFlights.Select(flight => flight.FlightId)]);
        }

        private static void EnsureEnoughVaryingFlights(string parameter, int varyingFlightCount)
        {
            if (varyingFlightCount < MinVaryingFlights)
            {
                throw new InvalidOperationException(
                    $"'{parameter}' varies in {varyingFlightCount} of the flights, " +
                    $"but it must vary in at least {MinVaryingFlights}.");
            }
        }

        private static bool IsConstant(Reading[] flight)
        {
            return flight.All(reading => reading.Value == flight[0].Value);
        }

        private void LogSearchLimits(ParameterFit[] fits)
        {
            for (int i = 0; i < fits.Length; i++)
            {
                NoiseFit noise = fits[i].Noise;

                if (noise.IsAtSearchLimit)
                {
                    Console.WriteLine(
                        $"[NoiseCalculator] Warning: the best Qc/R for '{_parameterNames[i]}' is at the search limit " +
                        $"({noise.Qc / noise.R:G1}). R = {noise.R:G4}, Qc = {noise.Qc:G4}.");
                }
            }
        }

        /// <summary>The fewer flights a parameter varies in, the less reliable its values are, especially h.</summary>
        private void LogFewestVaryingFlights(ParameterFit[] fits, int flightCount)
        {
            int fewest = fits.Min(fit => fit.VaryingFlightIds.Count);
            IEnumerable<string> names = _parameterNames.Where((_, i) => fits[i].VaryingFlightIds.Count == fewest);

            Console.WriteLine(
                $"[NoiseCalculator] Fewest flights a parameter varies in: " +
                $"{fewest} of {flightCount} ({string.Join(", ", names)}).");
        }

        private static NoiseResult CreateResult(ParameterFit[] fits, FlightDocument[] flights)
        {
            Dictionary<string, bool[]> isVaryingByFlight = flights.ToDictionary(
                flight => flight.Id,
                flight => fits.Select(fit => fit.VaryingFlightIds.Contains(flight.Id)).ToArray());

            return new NoiseResult
            {
                R0 = new R0Result
                {
                    R0DiagonalVector = Vector<double>.Build.DenseOfEnumerable(fits.Select(fit => fit.Noise.R))
                },
                Qc = new QcResult
                {
                    QcVector = Vector<double>.Build.DenseOfEnumerable(fits.Select(fit => fit.Noise.Qc))
                },
                VaryingParameters = new VaryingParameters(isVaryingByFlight)
            };
        }
    }
}
