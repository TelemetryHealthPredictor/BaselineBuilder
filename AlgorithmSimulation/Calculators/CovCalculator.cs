using AlgoLib.Data.Result_Objects;
using BaselineBuilderNew.Data.ResultObjects;
using BaselineBuilderNew.AlgorithmSimulation.Calculators;
using BaselineBuilderNew.State.Abstractions;
using BaselineBuilderNew.State.Model;
using MathNet.Numerics.LinearAlgebra;
using Microsoft.Extensions.Logging;

internal class CovCalculator : IStatefulCalculator<PairCovarianceState>
{
    private const double MinEigenvalue = 1e-10;

    private readonly int _dimension;
    private readonly ILogger<CovCalculator> _logger;

    private double? _threshold;

    private long _trimmedCount;
    private long _keptCount;

    private bool[]? _isVarying;
    private long _flightCount;
    private readonly double[] _flightMean;
    private readonly double[] _delta;
    private readonly double[,] _flightCoMoment;

    private bool _flightStarted = false;

    private readonly long[,] _pairCount;
    private readonly double[,] _pairMeanI;
    private readonly double[,] _pairMeanJ;
    private readonly double[,] _pairCoMoment;

    public CovCalculator(int dimension, ILogger<CovCalculator> logger)
    {
        _dimension = dimension;
        _logger = logger;

        _flightMean = new double[dimension];
        _delta = new double[dimension];
        _flightCoMoment = new double[dimension, dimension];

        _pairCount = new long[dimension, dimension];
        _pairMeanI = new double[dimension, dimension];
        _pairMeanJ = new double[dimension, dimension];
        _pairCoMoment = new double[dimension, dimension];
    }

    public void Init(ZVectorPercentileResult cutOff)
    {
        _threshold = cutOff.Threshold;
    }

    public void StartFlight(bool[] isVarying)
    {
        _isVarying = isVarying;
        _flightStarted = true;

        _flightCount = 0;
        Array.Clear(_flightMean);
        Array.Clear(_flightCoMoment);
    }

    public void RecalculateCovariance(KalmanFilterResult result)
    {
        if (_threshold is null || !_flightStarted)
        {
            throw new InvalidOperationException($"{nameof(Init)} and {nameof(StartFlight)} must be called first.");
        }

        Vector<double> z = result.ParameterZScores;

        if (ZVectorPercentileCalculator.IdentityDistanceSquared(z) > _threshold)
        {
            _trimmedCount++;
            return;
        }

        _keptCount++;
        _flightCount++;

        for (int i = 0; i < _dimension; i++)
        {
            _delta[i] = z[i] - _flightMean[i];
            _flightMean[i] += _delta[i] / _flightCount;
        }

        for (int i = 0; i < _dimension; i++)
        {
            for (int j = i; j < _dimension; j++)
            {
                _flightCoMoment[i, j] += _delta[i] * (z[j] - _flightMean[j]);
            }
        }
    }

    public void EndFlight()
    {
        if (!_flightStarted)
        {
            throw new InvalidOperationException($"{nameof(StartFlight)} must be called first.");
        }

        bool[] isVarying = _isVarying!;

        if (_flightCount > 0)
        {
            for (int i = 0; i < _dimension; i++)
            {
                for (int j = i; j < _dimension; j++)
                {
                    if (isVarying[i] && isVarying[j])
                        AddFlightToPair(i, j);
                }
            }
        }

        _isVarying = null;
        _flightStarted = false;
    }

    public void LoadState(PairCovarianceState state)
    {
        if (!state.HasDimension(_dimension))
        {
            throw new InvalidOperationException(
                $"The saved covariance state doesn't match {_dimension} parameters. " +
                "The parameter list changed, so a full rebuild is needed.");
        }

        int index = 0;

        for (int i = 0; i < _dimension; i++)
        {
            for (int j = i; j < _dimension; j++)
            {
                _pairCount[i, j] = state.Counts[index];
                _pairMeanI[i, j] = state.MeansI[index];
                _pairMeanJ[i, j] = state.MeansJ[index];
                _pairCoMoment[i, j] = state.CoMoments[index];
                index++;
            }
        }
    }

    public PairCovarianceState ExportState()
    {
        PairCovarianceState state = PairCovarianceState.Empty(_dimension);

        int index = 0;

        for (int i = 0; i < _dimension; i++)
        {
            for (int j = i; j < _dimension; j++)
            {
                state.Counts[index] = _pairCount[i, j];
                state.MeansI[index] = _pairMeanI[i, j];
                state.MeansJ[index] = _pairMeanJ[i, j];
                state.CoMoments[index] = _pairCoMoment[i, j];
                index++;
            }
        }

        return state;
    }

    public CovResult GetCovarianceMatrix()
    {
        long total = _keptCount + _trimmedCount;
        double trimmedPercent = total > 0 ? 100.0 * _trimmedCount / total : 0.0;
        _logger.LogInformation(
            "Kept {Kept} z-vectors, trimmed {Trimmed} ({TrimmedPercent:F2}%).",
            _keptCount, _trimmedCount, trimmedPercent);

        Matrix<double> cov = Matrix<double>.Build.Dense(_dimension, _dimension);

        for (int i = 0; i < _dimension; i++)
        {
            for (int j = i; j < _dimension; j++)
            {
                double value = _pairCount[i, j] >= 2 ? _pairCoMoment[i, j] / (_pairCount[i, j] - 1) : 0.0;

                cov[i, j] = value;
                cov[j, i] = value;
            }
        }

        for (int i = 0; i < _dimension; i++)
        {
            double variance = cov[i, i];

            bool isProblematic = variance == 0.0
                || double.IsNaN(variance)
                || double.IsInfinity(variance);

            if (!isProblematic)
                continue;

            for (int k = 0; k < _dimension; k++)
            {
                cov[i, k] = 0.0;
                cov[k, i] = 0.0;
            }

            cov[i, i] = 1.0;
        }

        EnsurePositiveDefinite(cov);

        return new CovResult { MDCovarianceMatrix = cov };
    }

    private void AddFlightToPair(int i, int j)
    {
        long previousCount = _pairCount[i, j];
        long count = previousCount + _flightCount;

        double deltaI = _flightMean[i] - _pairMeanI[i, j];
        double deltaJ = _flightMean[j] - _pairMeanJ[i, j];
        double flightShare = (double)_flightCount / count;

        _pairCoMoment[i, j] += _flightCoMoment[i, j] + deltaI * deltaJ * previousCount * flightShare;
        _pairMeanI[i, j] += deltaI * flightShare;
        _pairMeanJ[i, j] += deltaJ * flightShare;
        _pairCount[i, j] = count;
    }

    private void EnsurePositiveDefinite(Matrix<double> cov)
    {
        Vector<double> stdDevs = cov.Diagonal().PointwiseSqrt();
        Matrix<double> correlation = cov.PointwiseDivide(stdDevs.OuterProduct(stdDevs));

        double[] eigenvalues = [.. correlation.Evd(Symmetricity.Symmetric).EigenValues.Select(value => value.Real)];
        double smallest = eigenvalues.Min();

        if (!(smallest > MinEigenvalue))
        {
            throw new InvalidOperationException(
                $"The covariance matrix isn't positive definite: its correlation matrix's smallest eigenvalue is {smallest:G4}.");
        }

        _logger.LogInformation(
            "Correlation matrix: smallest eigenvalue {SmallestEigenvalue:G4}, condition number {ConditionNumber:G4}.",
            smallest, eigenvalues.Max() / smallest);
    }
}
