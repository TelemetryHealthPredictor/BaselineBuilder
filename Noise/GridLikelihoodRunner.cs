using AlgoLib.Algorithms.Implementations.Helpers.Kalman;
using BaselineBuilderNew.Data.BaselineData;

namespace BaselineBuilderNew.Noise
{
    internal sealed record FlightGridSums(long Count, double[] SumNis, double[] SumLnS);

    internal sealed class GridLikelihoodRunner
    {
        private const double UnitR = 1.0;

        public const int MinReadings = 2;

        private readonly GridDefinition _grid;

        public GridLikelihoodRunner(GridDefinition grid)
        {
            _grid = grid;
        }

        public FlightGridSums Run(Reading[] readings, bool isCircular)
        {
            if (readings.Length < MinReadings)
            {
                throw new ArgumentException(
                    $"At least {MinReadings} readings are needed, but there are {readings.Length}.", nameof(readings));
            }

            double[] sumNis = new double[_grid.Count];
            double[] sumLnS = new double[_grid.Count];

            for (int g = 0; g < _grid.Count; g++)
            {
                (sumNis[g], sumLnS[g]) = RunUnitFilter(readings, _grid.Ratios[g], isCircular);
            }

            return new FlightGridSums(readings.Length - 1, sumNis, sumLnS);
        }

        private static (double SumNis, double SumLnS) RunUnitFilter(Reading[] readings, double ratio, bool isCircular)
        {
            StateEstimate estimate = new(readings[0].Value, UnitR, readings[0].TimestampMs, isCircular);

            double sumNis = 0.0;
            double sumLnS = 0.0;

            foreach (Reading reading in readings.AsSpan(1))
            {
                estimate.Predict(reading.TimestampMs, ratio);
                Innovation innovation = estimate.ComputeInnovation(reading.Value, UnitR);
                estimate.Update(innovation);

                sumNis += innovation.ZScore * innovation.ZScore;
                sumLnS += Math.Log(innovation.Variance);
            }

            return (sumNis, sumLnS);
        }
    }
}
