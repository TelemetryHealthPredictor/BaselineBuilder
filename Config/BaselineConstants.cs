using StatsLib;

namespace BaselineBuilderNew.Config
{
    /// <summary>
    /// Fixed values the builder's calculations use, kept in one place so <see cref="Builders.SettingsSnapshotBuilder"/>
    /// can record them in the saved state.
    /// </summary>
    internal static class BaselineConstants
    {
        /// <summary>The ‖z‖² quantile kept for the covariance: the lowest 98% of frames, the top 2% trimmed.</summary>
        public const double ZTrimQuantile = 0.98;

        /// <summary>The percentiles of both ladders (d² and cusumRaw), in this order in the CSVs.</summary>
        public static readonly double[] LadderPercentiles = { 0.0, 90.0, 99.0, 99.9, 99.99 };

        /// <summary>TDigest accuracy; the library's own default.</summary>
        public const double TDigestAccuracy = 0.02;

        /// <summary>TDigest compression constant; the library's own default.</summary>
        public const double TDigestCompression = 25;

        /// <summary>Raised whenever the layout of baseline-state.json changes, so an old file isn't misread.</summary>
        public const int StateFormatVersion = 1;

        /// <summary>A new, empty digest with the constants above. Every digest in the builder starts here.</summary>
        public static TDigest CreateDigest()
        {
            return new TDigest(TDigestAccuracy, TDigestCompression);
        }
    }
}
