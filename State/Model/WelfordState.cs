namespace BaselineBuilderNew.State.Model
{
    internal sealed record WelfordState(long[] Counts, double[] Means, double[] M2)
    {
        public static WelfordState Empty(int parameterCount)
        {
            return new WelfordState(new long[parameterCount], new double[parameterCount], new double[parameterCount]);
        }

        public bool HasLength(int parameterCount)
        {
            return Counts.Length == parameterCount
                && Means.Length == parameterCount
                && M2.Length == parameterCount;
        }
    }
}
