using BaselineBuilderNew.Data.ResultObjects;
using BaselineBuilderNew.State.Model;

namespace BaselineBuilderNew.Passes.PassModels
{
    internal sealed record CusumRawInput(
        NoiseResult Noise,
        CusumSlacksResult Slacks,
        CusumsPercentilesResult Thresholds,
        DigestState State);

    internal sealed record CusumRawOutput(CusumRawPercentilesResult CusumRawThresholds, DigestState State);
}
