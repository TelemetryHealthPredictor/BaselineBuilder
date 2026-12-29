using BaselineBuilderNew.Data.ResultObjects;
using BaselineBuilderNew.State.Model;

namespace BaselineBuilderNew.Passes.PassModels
{
    internal sealed record ZStatsInput(NoiseResult Noise, DigestState CutOffState, WelfordState SlackState);

    internal sealed record ZStatsOutput(
        ZVectorPercentileResult CutOff,
        CusumSlacksResult Slacks,
        DigestState CutOffState,
        WelfordState SlackState);
}
