using BaselineBuilderNew.Data.ResultObjects;
using BaselineBuilderNew.State.Model;

namespace BaselineBuilderNew.Passes.PassModels
{
    /// <param name="Noise">R, Qc and which parameters vary in each new flight, from <see cref="NoisePass"/>.</param>
    /// <param name="CutOff">This run's ‖z‖² cut-off, from <see cref="ZStatsPass"/>.</param>
    /// <param name="State">The saved pair totals, or <see cref="PairCovarianceState.Empty"/> for the first build.</param>
    internal sealed record CovarianceInput(NoiseResult Noise, ZVectorPercentileResult CutOff, PairCovarianceState State);

    /// <param name="Covariance">Σ over every flight in the baseline.</param>
    internal sealed record CovarianceOutput(CovResult Covariance, PairCovarianceState State);
}
