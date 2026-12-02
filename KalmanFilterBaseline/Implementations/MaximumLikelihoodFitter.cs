using BaselineBuilderNew.Data.BaselineData;
using BaselineBuilderNew.Data.ResultObjects;
using MathNet.Numerics;

namespace BaselineBuilderNew.KalmanFilterBaseline.Implementations
{
    /// <summary>Finds the Qc / R with the lowest cost for one parameter.</summary>
    internal class MaximumLikelihoodFitter
    {
        // The search runs over log10(Qc / R)
        private const int MinExponent = -8;
        private const int MaxExponent = 8;
        private const double Tolerance = 1e-4;

        /// <param name="isCircular">Whether the parameter is an angle that wraps at ±180 degrees.</param>
        public NoiseFit Fit(Reading[][] flights, bool isCircular)
        {
            NoiseFit FitAt(double exponent) =>
                LikelihoodCalculator.FitAtRatio(flights, Math.Pow(10.0, exponent), isCircular);

            double CostAt(double exponent) => FitAt(exponent).Cost;

            // The cost can have more than one low point, so find the right area before refining
            int coarse = FindCoarseMinimum(CostAt);

            if (coarse is MinExponent or MaxExponent)
            {
                return FitAt(coarse) with { IsAtSearchLimit = true };
            }

            double refined = FindMinimum.OfScalarFunctionConstrained(CostAt, coarse - 1, coarse + 1, Tolerance);

            return FitAt(refined);
        }

        private static int FindCoarseMinimum(Func<double, double> costAt)
        {
            return Enumerable
                .Range(MinExponent, MaxExponent - MinExponent + 1)
                .MinBy(exponent => costAt(exponent));
        }
    }
}
