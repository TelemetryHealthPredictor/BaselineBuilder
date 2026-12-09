namespace BaselineBuilderNew.State.Model
{
    /// <summary>
    /// The covariance totals of every pair of parameters (i, j), i ≤ j, over the flights where both vary.
    /// Each pair can use different flights, so each one keeps its own count and means.
    /// The upper triangle is stored row by row: (0,0), (0,1), …, (0,n−1), (1,1), (1,2), …, (n−1,n−1).
    /// </summary>
    internal sealed record PairCovarianceState(long[] Counts, double[] MeansI, double[] MeansJ, double[] CoMoments)
    {
        /// <summary>No flights yet: the state of the first build.</summary>
        public static PairCovarianceState Empty(int dimension)
        {
            int length = TriangleLength(dimension);
            return new PairCovarianceState(new long[length], new double[length], new double[length], new double[length]);
        }

        /// <summary>The number of pairs with i ≤ j: n(n+1)/2.</summary>
        public static int TriangleLength(int dimension)
        {
            return dimension * (dimension + 1) / 2;
        }

        public bool HasDimension(int dimension)
        {
            int length = TriangleLength(dimension);

            return Counts.Length == length
                && MeansI.Length == length
                && MeansJ.Length == length
                && CoMoments.Length == length;
        }
    }
}
