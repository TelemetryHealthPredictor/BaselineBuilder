using BaselineBuilderNew.Config;
using BaselineBuilderNew.Data.ResultObjects;
using BaselineBuilderNew.State.Abstractions;
using BaselineBuilderNew.State.Model;
using StatsLib;

namespace BaselineBuilderNew.AlgorithmSimulation.Calculators
{
    /// <summary>
    /// A ladder of percentiles over every frame of every flight in the baseline.
    /// Two instances are registered, one per ladder (see <see cref="PercentilesCalculatorKeys"/>),
    /// so each keeps and saves its own digest.
    /// </summary>
    internal class PercentilesCalculator : IStatefulCalculator<DigestState>
    {
        private const int MinimumSamples = 10_000;

        private TDigest _digest = BaselineConstants.CreateDigest();

        public void RecalculatePercentiles(double value)
        {
            _digest.Add(value);
        }

        public void LoadState(DigestState state)
        {
            _digest = new TDigest(state.Serialized);
        }

        public DigestState ExportState()
        {
            return new DigestState(_digest.Serialize());
        }

        public MDPercentilesResult GetMDPercentileValues()
        {
            double[] thresholds = GetPercentilesGeneric();

            return new MDPercentilesResult
            {
                Percentiles = (double[])BaselineConstants.LadderPercentiles.Clone(),
                Thresholds = thresholds
            };
        }

        public CusumRawPercentilesResult GetRawPercentileValues()
        {
            double[] thresholds = GetPercentilesGeneric();

            return new CusumRawPercentilesResult()
            {
                Percentiles = (double[])BaselineConstants.LadderPercentiles.Clone(),
                Thresholds = thresholds
            };
        }

        private double[] GetPercentilesGeneric()
        {
            // The digest's count is saved with it, so it covers every flight in the baseline
            if (_digest.Count < MinimumSamples)
            {
                throw new InvalidOperationException(
                    $"Not enough data: {_digest.Count} samples, at least {MinimumSamples} required.");
            }

            double[] thresholds = new double[BaselineConstants.LadderPercentiles.Length];

            for (int i = 0; i < BaselineConstants.LadderPercentiles.Length; i++)
            {
                thresholds[i] = _digest.Quantile(BaselineConstants.LadderPercentiles[i] / 100.0);
            }

            return thresholds;
        }
    }
}
