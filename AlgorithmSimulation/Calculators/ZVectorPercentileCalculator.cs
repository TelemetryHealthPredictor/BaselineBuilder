using AlgoLib.Data.Result_Objects;
using BaselineBuilderNew.Config;
using BaselineBuilderNew.Data.ResultObjects;
using BaselineBuilderNew.State.Abstractions;
using BaselineBuilderNew.State.Model;
using MathNet.Numerics.LinearAlgebra;
using StatsLib;

namespace BaselineBuilderNew.AlgorithmSimulation.Calculators
{
    /// <summary>
    /// Finds the cut-off used to trim extreme z-vectors before the covariance is estimated.
    /// Σ isn't known yet, so the distance uses the identity matrix in its place: d² = zᵀ I z = ‖z‖².
    /// </summary>
    internal class ZVectorPercentileCalculator : IStatefulCalculator<DigestState>
    {
        private const int MinimumSamples = 10_000;

        private TDigest _digest = BaselineConstants.CreateDigest();

        /// <summary>
        /// The squared distance shared by both sweeps, so the cut-off and the trim compare the same number.
        /// </summary>
        public static double IdentityDistanceSquared(Vector<double> z)
        {
            return z.DotProduct(z);
        }

        public void AddZVector(KalmanFilterResult result)
        {
            _digest.Add(IdentityDistanceSquared(result.ParameterZScores));
        }

        public void LoadState(DigestState state)
        {
            _digest = new TDigest(state.Serialized);
        }

        public DigestState ExportState()
        {
            return new DigestState(_digest.Serialize());
        }

        public ZVectorPercentileResult GetResult()
        {
            // The digest's count is saved with it, so it covers every flight in the baseline
            if (_digest.Count < MinimumSamples)
            {
                throw new InvalidOperationException(
                    $"Not enough data: {_digest.Count} samples, at least {MinimumSamples} required.");
            }

            return new ZVectorPercentileResult
            {
                Threshold = _digest.Quantile(BaselineConstants.ZTrimQuantile)
            };
        }
    }
}
