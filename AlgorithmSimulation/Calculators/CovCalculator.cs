using AlgoLib.Data.Result_Objects;
using BaselineBuilderNew.Data.ResultObjects;
using BaselineBuilderNew.AlgorithmSimulation.Calculators;
using MathNet.Numerics.LinearAlgebra;

/// <summary>
/// Calculates the covariance of the z-vectors. Each pair of parameters only uses the flights where both of them vary.
/// </summary>
internal class CovCalculator
{
    // At or below this, the correlation matrix's smallest eigenvalue can't be told apart from 0 (rounding error)
    private const double MinEigenvalue = 1e-10;

    private readonly int _dimension;

    // z-vectors whose ‖z‖² is above this cut-off are left out of the covariance
    private double? _threshold;
    private long _trimmedCount;
    private long _keptCount;

    // ---- Current flight only: Welford's online algorithm over every parameter ----
    private bool[]? _isVarying;
    private long _flightCount;
    private readonly double[] _flightMean;
    private readonly double[] _delta;
    private readonly double[,] _flightCoMoment;   // sum of (xi - meanI)(xj - meanJ), stored at [i, j], i <= j

    // ---- Completed flights: [i, j], i <= j, only covers the flights where both parameters vary ----
    // The means are stored per pair, because each pair can use different flights
    private readonly long[,] _pairCount;
    private readonly double[,] _pairMeanI;
    private readonly double[,] _pairMeanJ;
    private readonly double[,] _pairCoMoment;

    public CovCalculator(int dimension)
    {
        _dimension = dimension;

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

    /// <param name="isVarying">Whether each parameter varies in the flight that's about to start.</param>
    public void StartFlight(bool[] isVarying)
    {
        _isVarying = isVarying;

        _flightCount = 0;
        Array.Clear(_flightMean);
        Array.Clear(_flightCoMoment);
    }

    public void RecalculateCovariance(KalmanFilterResult result)
    {
        if (_threshold is null || _isVarying is null)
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

    /// <summary>
    /// Adds the finished flight to every pair of parameters that both vary in it.
    /// Must only be called once the flight's frames have fully drained through the pipeline.
    /// </summary>
    public void EndFlight()
    {
        bool[] isVarying = _isVarying
            ?? throw new InvalidOperationException($"{nameof(StartFlight)} must be called first.");

        // Nothing to add, and adding it would divide by 0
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

        // The next flight must call StartFlight first
        _isVarying = null;
    }

    public CovResult GetCovarianceMatrix()
    {
        long total = _keptCount + _trimmedCount;
        double trimmedPercent = total > 0 ? 100.0 * _trimmedCount / total : 0.0;
        Console.WriteLine($"[CovCalculator] Kept {_keptCount} z-vectors, trimmed {_trimmedCount} ({trimmedPercent:F2}%).");

        Matrix<double> cov = Matrix<double>.Build.Dense(_dimension, _dimension);

        for (int i = 0; i < _dimension; i++)
        {
            for (int j = i; j < _dimension; j++)
            {
                // 0 if the two parameters never vary in the same flight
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

    /// <summary>
    /// Combines the flight's count, means and co-moment with the pair's totals from earlier flights
    /// (Chan et al.'s parallel version of Welford's algorithm).
    /// </summary>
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

    /// <summary>
    /// Pairs can use different flights, so the matrix might not be positive definite, and d² could be negative.
    /// This checks the correlation matrix, because that's what Mahalanobis inverts.
    /// </summary>
    private static void EnsurePositiveDefinite(Matrix<double> cov)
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

        Console.WriteLine(
            $"[CovCalculator] Correlation matrix: smallest eigenvalue {smallest:G4}, " +
            $"condition number {eigenvalues.Max() / smallest:G4}.");
    }
}
