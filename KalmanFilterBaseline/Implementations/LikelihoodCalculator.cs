using AlgoLib.Algorithms.Implementations.Helpers.Kalman;
using BaselineBuilderNew.Data.BaselineData;
using BaselineBuilderNew.Data.ResultObjects;

namespace BaselineBuilderNew.KalmanFilterBaseline.Implementations
{
    /// <summary>
    /// Finds the best R for one Qc / R and scores it by the average of ln(S) + y²/S (lower is better).
    /// Uses AlgoLib's Kalman calculations, with Sage-Husa off.
    /// </summary>
    internal static class LikelihoodCalculator
    {
        public static NoiseFit FitAtRatio(Reading[][] flights, double ratio, bool isCircular)
        {
            (double meanLogVariance, double meanNis) = RunFilter(flights, r: 1.0, qc: ratio, isCircular);

            // Scaling R and Qc together doesn't change the predictions, so the best R is the mean NIS.
            // With that R, the average y²/S is always 1, so it's left out of the cost.
            double r = meanNis;
            double cost = Math.Log(r) + meanLogVariance;

            return new NoiseFit(r, ratio * r, cost);
        }

        private static (double MeanLogVariance, double MeanNis) RunFilter
        (
            Reading[][] flights,
            double r,
            double qc,
            bool isCircular
        )
        {
            double logVarianceSum = 0.0;
            double nisSum = 0.0;
            long count = 0;

            foreach (Reading[] flight in flights)
            {
                StateEstimate estimate = new(flight[0].Value, r, flight[0].TimestampMs, isCircular);

                foreach (Reading reading in flight.AsSpan(1))
                {
                    estimate.Predict(reading.TimestampMs, qc);
                    Innovation innovation = estimate.ComputeInnovation(reading.Value, r);
                    estimate.Update(innovation);

                    logVarianceSum += Math.Log(innovation.Variance);
                    nisSum += innovation.ZScore * innovation.ZScore;
                    count++;
                }
            }

            return (logVarianceSum / count, nisSum / count);
        }
    }
}
