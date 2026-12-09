using BaselineBuilderNew.Data.ResultObjects;
using BaselineBuilderNew.State.Model;

namespace BaselineBuilderNew.Passes.PassModels
{
    /// <param name="Noise">R, Qc and which parameters vary in each new flight, from <see cref="NoisePass"/>.</param>
    /// <param name="CutOffState">The saved ‖z‖² digest, or <see cref="DigestState.Empty"/> for the first build.</param>
    /// <param name="SlackState">The saved z-score totals, or <see cref="WelfordState.Empty"/> for the first build.</param>
    internal sealed record ZStatsInput(NoiseResult Noise, DigestState CutOffState, WelfordState SlackState);

    /// <param name="CutOff">The ‖z‖² cut-off used to trim the covariance.</param>
    /// <param name="Slacks">The CUSUM slack k per parameter.</param>
    internal sealed record ZStatsOutput(
        ZVectorPercentileResult CutOff,
        CusumSlacksResult Slacks,
        DigestState CutOffState,
        WelfordState SlackState);
}
