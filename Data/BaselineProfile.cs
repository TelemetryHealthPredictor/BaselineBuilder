using BaselineBuilderNew.Data.ResultObjects;

namespace BaselineBuilderNew.Data
{
    /// <summary>The 7 values THP reads, from one run, over every flight in the baseline.</summary>
    internal sealed record BaselineProfile(
        R0Result R0,
        QcResult Qc,
        CovResult Covariance,
        CusumSlacksResult Slacks,
        MDPercentilesResult MdLadder,
        CusumsPercentilesResult CusumThresholds,
        CusumRawPercentilesResult CusumRawLadder);
}
