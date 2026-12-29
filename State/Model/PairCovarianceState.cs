namespace BaselineBuilderNew.State.Model
{
    internal sealed record PairCovarianceState(long[] Counts, double[] MeansI, double[] MeansJ, double[] CoMoments)
    {
        public static PairCovarianceState Empty(int dimension)
        {
            int length = TriangleLength(dimension);
            return new PairCovarianceState(new long[length], new double[length], new double[length], new double[length]);
        }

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
