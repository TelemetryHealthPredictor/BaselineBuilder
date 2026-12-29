using BaselineBuilderNew.Data.BaselineData;
using BaselineBuilderNew.Data.ResultObjects;
using BaselineBuilderNew.State.Abstractions;
using BaselineBuilderNew.State.Model;
using ThpUtils.Naming;

namespace BaselineBuilderNew.Noise
{
    internal sealed class NoiseGridCalculator : IStatefulCalculator<NoiseGridState>
    {
        private const int MinVaryingFlights = 2;

        private readonly GridDefinition _grid;
        private readonly GridLikelihoodRunner _runner;
        private readonly GridMinimumFinder _finder;
        private readonly string[] _parameterNames;

        private NoiseGridState _state;

        public NoiseGridCalculator
        (
            GridDefinition grid,
            GridLikelihoodRunner runner,
            GridMinimumFinder finder,
            NamingData namingData
        )
        {
            _grid = grid;
            _runner = runner;
            _finder = finder;
            _parameterNames = namingData.ParameterNames;

            _state = NoiseGridState.Empty(_parameterNames.Length, _grid.Count);
        }

        public IReadOnlyList<int> VaryingFlightCounts => _state.VaryingFlightCounts;

        public void LoadState(NoiseGridState state)
        {
            EnsureShape(state);

            _state = state.DeepCopy();
        }

        public NoiseGridState ExportState()
        {
            return _state.DeepCopy();
        }

        public bool AddFlight(int parameterIndex, Reading[] readings, bool isCircular)
        {
            if (readings.Length < GridLikelihoodRunner.MinReadings || IsConstant(readings))
            {
                return false;
            }

            FlightGridSums sums = _runner.Run(readings, isCircular);

            double[] sumNis = _state.SumNis[parameterIndex];
            double[] sumLnS = _state.SumLnS[parameterIndex];

            for (int gridIndex = 0; gridIndex < _grid.Count; gridIndex++)
            {
                sumNis[gridIndex] += sums.SumNis[gridIndex];
                sumLnS[gridIndex] += sums.SumLnS[gridIndex];
            }

            _state.Counts[parameterIndex] += sums.Count;
            _state.VaryingFlightCounts[parameterIndex]++;

            return true;
        }

        public NoiseFit[] GetResult()
        {
            NoiseFit[] fits = new NoiseFit[_parameterNames.Length];

            for (int paramIndex = 0; paramIndex < fits.Length; paramIndex++)
            {
                fits[paramIndex] = FitParameter(paramIndex);
            }

            return fits;
        }

        private NoiseFit FitParameter(int paramIndex)
        {
            string paramName = _parameterNames[paramIndex];
            int varyingFlights = _state.VaryingFlightCounts[paramIndex];

            if (varyingFlights < MinVaryingFlights)
            {
                throw new InvalidOperationException(
                    $"'{paramName}' varies in {varyingFlights} of the baseline's flights, " +
                    $"but it must vary in at least {MinVaryingFlights}.");
            }

            double count = _state.Counts[paramIndex];
            double[] sumNis = _state.SumNis[paramIndex];
            double[] sumLnS = _state.SumLnS[paramIndex];

            double[] costs = new double[_grid.Count];

            for (int gridIndex = 0; gridIndex < costs.Length; gridIndex++)
            {
                costs[gridIndex] = Math.Log(sumNis[gridIndex] / count) + sumLnS[gridIndex] / count;
            }

            GridMinimum minimum;

            try
            {
                minimum = _finder.Find(costs);
            }
            catch (ArgumentException ex)
            {
                throw new InvalidOperationException($"Couldn't fit R and Qc for '{paramName}'.", ex);
            }

            int best = minimum.Index;
            double r = sumNis[best] / count;

            return new NoiseFit(r, _grid.Ratios[best] * r, costs[best])
            {
                IsAtSearchLimit = minimum.IsAtSearchLimit
            };
        }

        private void EnsureShape(NoiseGridState state)
        {
            int parameters = _parameterNames.Length;

            bool rowsMatch =
                state.Counts.Length == parameters &&
                state.VaryingFlightCounts.Length == parameters &&
                state.SumNis.Length == parameters &&
                state.SumLnS.Length == parameters &&
                state.SumNis.All(row => row.Length == _grid.Count) &&
                state.SumLnS.All(row => row.Length == _grid.Count);

            if (!rowsMatch)
            {
                throw new InvalidOperationException(
                    $"The saved noise grid state doesn't match {parameters} parameters and {_grid.Count} grid points. " +
                    "The parameter list or the grid changed, so a full rebuild is needed.");
            }
        }

        private static bool IsConstant(Reading[] readings)
        {
            return readings.All(reading => reading.Value == readings[0].Value);
        }
    }
}
