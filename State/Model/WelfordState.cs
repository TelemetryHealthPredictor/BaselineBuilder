namespace BaselineBuilderNew.State.Model
{
    /// <summary>
    /// Welford's running count, mean and sum of squared differences from the mean (M2), one per parameter.
    /// Used for k (the z-scores) and for h (the per-flight CUSUM maximums).
    /// </summary>
    internal sealed record WelfordState(long[] Counts, double[] Means, double[] M2)
    {
        /// <summary>No flights yet: the state of the first build.</summary>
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
