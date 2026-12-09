using BaselineBuilderNew.Data.ResultObjects;
using BaselineBuilderNew.State.Model;

namespace BaselineBuilderNew.Passes.PassModels
{
    /// <param name="Noise">R, Qc and which parameters vary in each new flight, from <see cref="NoisePass"/>.</param>
    /// <param name="Covariance">Σ, from <see cref="CovariancePass"/>.</param>
    /// <param name="Slacks">k, from <see cref="ZStatsPass"/>.</param>
    /// <param name="MdLadderState">The saved d² digest, or <see cref="DigestState.Empty"/> for the first build.</param>
    /// <param name="CusumMaximaState">The saved per-flight CUSUM maxima totals, or <see cref="WelfordState.Empty"/>.</param>
    internal sealed record MdCusumInput(
        NoiseResult Noise,
        CovResult Covariance,
        CusumSlacksResult Slacks,
        DigestState MdLadderState,
        WelfordState CusumMaximaState);

    /// <param name="MdLadder">The d² ladder.</param>
    /// <param name="Thresholds">The CUSUM threshold h per parameter.</param>
    internal sealed record MdCusumOutput(
        MDPercentilesResult MdLadder,
        CusumsPercentilesResult Thresholds,
        DigestState MdLadderState,
        WelfordState CusumMaximaState);
}
