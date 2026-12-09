using BaselineBuilderNew.Data.ResultObjects;
using BaselineBuilderNew.State.Model;

namespace BaselineBuilderNew.Passes.PassModels
{
    /// <param name="Noise">R and Qc, from <see cref="NoisePass"/>. This pass doesn't use which parameters vary.</param>
    /// <param name="Slacks">k, from <see cref="ZStatsPass"/>.</param>
    /// <param name="Thresholds">h, from <see cref="MdCusumPass"/>.</param>
    /// <param name="State">The saved cusumRaw digest, or <see cref="DigestState.Empty"/> for the first build.</param>
    internal sealed record CusumRawInput(
        NoiseResult Noise,
        CusumSlacksResult Slacks,
        CusumsPercentilesResult Thresholds,
        DigestState State);

    /// <param name="CusumRawLadder">The cusumRaw ladder.</param>
    internal sealed record CusumRawOutput(CusumRawPercentilesResult CusumRawLadder, DigestState State);
}
