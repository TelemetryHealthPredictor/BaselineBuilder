using BaselineBuilderNew.Config;
using BaselineBuilderNew.Data.ResultObjects;
using BaselineBuilderNew.State.Abstractions;
using BaselineBuilderNew.State.Model;
using StatsLib;

namespace BaselineBuilderNew.AlgorithmSimulation.Calculators
{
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
                Percentiles = (double[])BaselineConstants.ThresholdPercentiles.Clone(),
                Thresholds = thresholds
            };
        }

        public CusumRawPercentilesResult GetRawPercentileValues()
        {
            double[] thresholds = GetPercentilesGeneric();

            return new CusumRawPercentilesResult()
            {
                Percentiles = (double[])BaselineConstants.ThresholdPercentiles.Clone(),
                Thresholds = thresholds
            };
        }

        private double[] GetPercentilesGeneric()
        {
            if (_digest.Count < MinimumSamples)
            {
                throw new InvalidOperationException(
                    $"Not enough data: {_digest.Count} samples, at least {MinimumSamples} required.");
            }

            double[] thresholds = new double[BaselineConstants.ThresholdPercentiles.Length];

            for (int i = 0; i < BaselineConstants.ThresholdPercentiles.Length; i++)
            {
                thresholds[i] = _digest.Quantile(BaselineConstants.ThresholdPercentiles[i] / 100.0);
            }

            return thresholds;
        }
    }
}
