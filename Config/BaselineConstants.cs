using StatsLib;

namespace BaselineBuilderNew.Config
{
    internal static class BaselineConstants
    {
        public const double ZTrimQuantile = 0.98;

        public static readonly double[] ThresholdPercentiles = { 0.0, 90.0, 99.0, 99.9, 99.99 };

        public const double TDigestAccuracy = 0.02;

        public const double TDigestCompression = 25;

        public const int StateFormatVersion = 1;

        public static TDigest CreateDigest()
        {
            return new TDigest(TDigestAccuracy, TDigestCompression);
        }
    }
}
