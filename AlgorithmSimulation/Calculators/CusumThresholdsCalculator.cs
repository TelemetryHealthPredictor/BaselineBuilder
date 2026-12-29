using BaselineBuilderNew.Data.BaselineData;
using BaselineBuilderNew.Data.ResultObjects;
using BaselineBuilderNew.State.Abstractions;
using BaselineBuilderNew.State.Model;
using MathNet.Numerics;
using ThpUtils.Naming;

namespace BaselineBuilderNew.AlgorithmSimulation.Calculators
{
    internal class CusumThresholdsCalculator : IStatefulCalculator<WelfordState>
    {
        private const int MinFlights = 2;

        private readonly string[] _parameterNames;
        private readonly double _probability;

        private bool[]? _isVarying;
        private readonly double[] _flightMax;

        private readonly long[] _flightCounts;
        private readonly double[] _means;
        private readonly double[] _m2;

        public CusumThresholdsCalculator(NamingData namingData, CusumData cusumData)
        {
            _parameterNames = namingData.ParameterNames;
            _probability = cusumData.ThresholdProbability;

            _flightMax = new double[_parameterNames.Length];
            _flightCounts = new long[_parameterNames.Length];
            _means = new double[_parameterNames.Length];
            _m2 = new double[_parameterNames.Length];
        }

        public void StartFlight(bool[] isVarying)
        {
            _isVarying = isVarying;
            Array.Clear(_flightMax);
        }

        public void RecalculateThresholds(double[] cusums)
        {
            if (cusums.Length != _flightMax.Length)
            {
                throw new ArgumentException(
                    $"Expected {_flightMax.Length} values but got {cusums.Length}.", nameof(cusums));
            }

            for (int i = 0; i < cusums.Length; i++)
            {
                _flightMax[i] = Math.Max(_flightMax[i], cusums[i]);
            }
        }

        public void EndFlight()
        {
            bool[] isVarying = _isVarying
                ?? throw new InvalidOperationException($"{nameof(StartFlight)} must be called first.");

            for (int i = 0; i < _flightMax.Length; i++)
            {
                if (isVarying[i])
                    AddFlightMax(i, _flightMax[i]);
            }

            _isVarying = null;
        }

        public void LoadState(WelfordState state)
        {
            if (!state.HasLength(_parameterNames.Length))
            {
                throw new InvalidOperationException(
                    $"The saved CUSUM threshold state doesn't match {_parameterNames.Length} parameters. " +
                    "The parameter list changed, so a full rebuild is needed.");
            }

            Array.Copy(state.Counts, _flightCounts, _flightCounts.Length);
            Array.Copy(state.Means, _means, _means.Length);
            Array.Copy(state.M2, _m2, _m2.Length);
        }

        public WelfordState ExportState()
        {
            return new WelfordState((long[])_flightCounts.Clone(), (double[])_means.Clone(), (double[])_m2.Clone());
        }

        public CusumsPercentilesResult GetPercentileValues()
        {
            double[] thresholds = new double[_parameterNames.Length];

            for (int i = 0; i < thresholds.Length; i++)
            {
                thresholds[i] = CalculateThreshold(i);
            }

            return new CusumsPercentilesResult
            {
                ThresholdsForCusums = thresholds
            };
        }

        private void AddFlightMax(int index, double flightMax)
        {
            _flightCounts[index]++;
            double delta = flightMax - _means[index];
            _means[index] += delta / _flightCounts[index];
            _m2[index] += delta * (flightMax - _means[index]);
        }

        private double CalculateThreshold(int index)
        {
            long count = _flightCounts[index];

            if (count < MinFlights)
            {
                throw new InvalidOperationException(
                    $"Not enough data for '{_parameterNames[index]}': it varies in {count} completed flights, " +
                    $"but at least {MinFlights} are required.");
            }

            double stdDev = Math.Sqrt(_m2[index] / (count - 1));
            double threshold = CalculateGumbelQuantile(_means[index], stdDev, _probability);

            if (!double.IsFinite(threshold) || threshold <= 0.0)
            {
                throw new InvalidOperationException(
                    $"The CUSUM threshold for '{_parameterNames[index]}' must be above 0, but it is {threshold}. " +
                    $"Its per-flight maximums have a mean of {_means[index]:G4} and a standard deviation of {stdDev:G4}.");
            }

            return threshold;
        }

        private static double CalculateGumbelQuantile(double mean, double stdDev, double probability)
        {
            double beta = stdDev * Math.Sqrt(6.0) / Math.PI;
            double mu = mean - Constants.EulerMascheroni * beta;

            return mu - beta * Math.Log(-Math.Log(probability));
        }
    }
}
