using AlgoLib.Data.Result_Objects;
using BaselineBuilderNew.Data.BaselineData;
using BaselineBuilderNew.Data.ResultObjects;
using BaselineBuilderNew.State.Abstractions;
using BaselineBuilderNew.State.Model;
using ThpUtils.Naming;

namespace BaselineBuilderNew.AlgorithmSimulation.Calculators
{
    internal class CusumSlackCalculator : IStatefulCalculator<WelfordState>
    {
        private const int MinimumSamplesPerParameter = 1_000;

        private readonly string[] _parameterNames;
        private readonly double _driftSize;

        private bool[]? _isVarying;

        private readonly long[] _counts;
        private readonly double[] _means;
        private readonly double[] _m2;

        public CusumSlackCalculator(NamingData namingData, CusumData cusumData)
        {
            _parameterNames = namingData.ParameterNames;
            _driftSize = cusumData.DriftSize;

            _counts = new long[_parameterNames.Length];
            _means = new double[_parameterNames.Length];
            _m2 = new double[_parameterNames.Length];
        }

        public void StartFlight(bool[] isVarying)
        {
            _isVarying = isVarying;
        }

        public void AddZScores(KalmanFilterResult result)
        {
            bool[] isVarying = _isVarying
                ?? throw new InvalidOperationException($"{nameof(StartFlight)} must be called first.");

            foreach (int index in result.IndicesMeasured)
            {
                if (!isVarying[index])
                    continue;

                double z = result.ParameterZScores[index];

                _counts[index]++;
                double delta = z - _means[index];
                _means[index] += delta / _counts[index];
                _m2[index] += delta * (z - _means[index]);
            }
        }

        public void LoadState(WelfordState state)
        {
            if (!state.HasLength(_parameterNames.Length))
            {
                throw new InvalidOperationException(
                    $"The saved CUSUM slack state doesn't match {_parameterNames.Length} parameters. " +
                    "The parameter list changed, so a full rebuild is needed.");
            }

            Array.Copy(state.Counts, _counts, _counts.Length);
            Array.Copy(state.Means, _means, _means.Length);
            Array.Copy(state.M2, _m2, _m2.Length);
        }

        public WelfordState ExportState()
        {
            return new WelfordState((long[])_counts.Clone(), (double[])_means.Clone(), (double[])_m2.Clone());
        }

        public CusumSlacksResult GetResult()
        {
            double[] slacks = new double[_parameterNames.Length];

            for (int i = 0; i < slacks.Length; i++)
            {
                if (_counts[i] < MinimumSamplesPerParameter)
                {
                    throw new InvalidOperationException(
                        $"Not enough z-scores for '{_parameterNames[i]}': {_counts[i]}, at least {MinimumSamplesPerParameter} required.");
                }

                double stdDev = Math.Sqrt(_m2[i] / (_counts[i] - 1));
                slacks[i] = _driftSize * stdDev;
            }

            return new CusumSlacksResult
            {
                Slacks = slacks
            };
        }
    }
}
