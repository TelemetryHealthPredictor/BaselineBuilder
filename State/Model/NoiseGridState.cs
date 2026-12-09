namespace BaselineBuilderNew.State.Model
{
    /// <summary>
    /// The noise fit's running totals over every flight in the baseline, per parameter.
    /// Only flights where the parameter varies are added.
    /// </summary>
    /// <param name="Counts">Graded readings per parameter. The same at every grid point.</param>
    /// <param name="SumNis">Σ NIS₁ per [parameter][grid point].</param>
    /// <param name="SumLnS">Σ ln S₁ per [parameter][grid point].</param>
    /// <param name="VaryingFlightCounts">Number of flights added per parameter.</param>
    internal sealed record NoiseGridState(long[] Counts, double[][] SumNis, double[][] SumLnS, int[] VaryingFlightCounts)
    {
        /// <summary>No flights yet: the state of the first build.</summary>
        public static NoiseGridState Empty(int parameterCount, int gridPointCount)
        {
            return new NoiseGridState
            (
                new long[parameterCount],
                CreateRows(parameterCount, gridPointCount),
                CreateRows(parameterCount, gridPointCount),
                new int[parameterCount]
            );
        }

        /// <summary>A copy that shares no arrays with this one.</summary>
        public NoiseGridState DeepCopy()
        {
            return new NoiseGridState
            (
                (long[])Counts.Clone(),
                [.. SumNis.Select(row => (double[])row.Clone())],
                [.. SumLnS.Select(row => (double[])row.Clone())],
                (int[])VaryingFlightCounts.Clone()
            );
        }

        private static double[][] CreateRows(int parameterCount, int gridPointCount)
        {
            double[][] rows = new double[parameterCount][];

            for (int p = 0; p < parameterCount; p++)
            {
                rows[p] = new double[gridPointCount];
            }

            return rows;
        }
    }
}
