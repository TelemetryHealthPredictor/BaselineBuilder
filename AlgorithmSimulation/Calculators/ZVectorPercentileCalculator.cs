using AlgoLib.Data.Result_Objects;
using BaselineBuilderNew.Config;
using BaselineBuilderNew.Data.ResultObjects;
using BaselineBuilderNew.State.Abstractions;
using BaselineBuilderNew.State.Model;
using MathNet.Numerics.LinearAlgebra;
using StatsLib;

namespace BaselineBuilderNew.AlgorithmSimulation.Calculators
{
    internal class ZVectorPercentileCalculator : IStatefulCalculator<DigestState>
    {
        private const int MinimumSamples = 10_000;

        private TDigest _digest = BaselineConstants.CreateDigest();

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
