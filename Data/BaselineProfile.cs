using BaselineBuilderNew.Data.ResultObjects;

namespace BaselineBuilderNew.Data
{
    internal sealed record BaselineProfile(
        R0Result R0,
        QcResult Qc,
        CovResult Covariance,
        CusumSlacksResult Slacks,
        MDPercentilesResult MdThresholds,
        CusumsPercentilesResult CusumThresholds,
        CusumRawPercentilesResult CusumRawThresholds);
}
