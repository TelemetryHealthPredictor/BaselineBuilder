namespace BaselineBuilderNew.State.Model
{
    internal sealed record NoiseGridState(long[] Counts, double[][] SumNis, double[][] SumLnS, int[] VaryingFlightCounts)
    {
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
