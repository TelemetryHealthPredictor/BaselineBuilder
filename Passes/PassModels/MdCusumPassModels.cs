using BaselineBuilderNew.Data.ResultObjects;
using BaselineBuilderNew.State.Model;

namespace BaselineBuilderNew.Passes.PassModels
{
    internal sealed record MdCusumInput(
        NoiseResult Noise,
        CovResult Covariance,
        CusumSlacksResult Slacks,
        DigestState MdThresholdsState,
        WelfordState CusumMaximaState);

    internal sealed record MdCusumOutput(
        MDPercentilesResult MdThresholds,
        CusumsPercentilesResult Thresholds,
        DigestState MdThresholdsState,
        WelfordState CusumMaximaState);
}
