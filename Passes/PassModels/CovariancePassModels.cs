using BaselineBuilderNew.Data.ResultObjects;
using BaselineBuilderNew.State.Model;

namespace BaselineBuilderNew.Passes.PassModels
{
    internal sealed record CovarianceInput(NoiseResult Noise, ZVectorPercentileResult CutOff, PairCovarianceState State);

    internal sealed record CovarianceOutput(CovResult Covariance, PairCovarianceState State);
}
