using AlgoLib.Algorithms.Implementations.Helpers.Kalman;
using BaselineBuilderNew.Data.BaselineData;

namespace BaselineBuilderNew.Noise
{
    /// <summary>
    /// One flight's sums for one parameter, at every grid point. Sums (not means) so they can be added across flights.
    /// </summary>
    /// <param name="Count">Number of graded readings (every reading after the first). The same at every grid point.</param>
    /// <param name="SumNis">Σ NIS₁ = Σ y²/S₁ of the unit filter, per grid point.</param>
    /// <param name="SumLnS">Σ ln S₁ of the unit filter, per grid point.</param>
    internal sealed record FlightGridSums(long Count, double[] SumNis, double[] SumLnS);

    /// <summary>
    /// Runs one flight's readings of one parameter through the unit filter (R = 1, Qc = ρ) at every grid point.
    /// Scaling R and Qc together doesn't change the predictions, so the unit filter is enough to grade each ρ;
    /// the best R for a ρ is found later from the summed NIS. Uses AlgoLib's Kalman calculations, with Sage-Husa off.
    /// </summary>
    internal sealed class GridLikelihoodRunner
    {
        private const double UnitR = 1.0;

        // The first reading only starts the filter, so there must be a second one to grade
        public const int MinReadings = 2;

        private readonly GridDefinition _grid;

        public GridLikelihoodRunner(GridDefinition grid)
        {
            _grid = grid;
        }

        /// <param name="isCircular">Whether the parameter is an angle that wraps at ±180 degrees.</param>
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
            // P₀ = R, so the start also scales with R and the scaling argument holds from the first reading
            StateEstimate estimate = new(readings[0].Value, UnitR, readings[0].TimestampMs, isCircular);

            double sumNis = 0.0;
            double sumLnS = 0.0;

            foreach (Reading reading in readings.AsSpan(1))
            {
                estimate.Predict(reading.TimestampMs, ratio); // Qc = ρ · R = ρ
                Innovation innovation = estimate.ComputeInnovation(reading.Value, UnitR);
                estimate.Update(innovation);

                sumNis += innovation.ZScore * innovation.ZScore;
                sumLnS += Math.Log(innovation.Variance);
            }

            return (sumNis, sumLnS);
        }
    }
}
