using BaselineBuilderNew.Config.Settings;

namespace BaselineBuilderNew.Output
{
    /// <summary>The file names of the 7 profile CSVs, as THP reads them.</summary>
    internal static class ProfileFiles
    {
        public static IReadOnlyList<string> Names(BaselineSettings settings)
        {
            return
            [
                settings.NameForQc,
                settings.NameForR0,
                settings.NameForCov,
                settings.NameForCusumSlacks,
                settings.NameForMDThresholds,
                settings.NameForCusumThresholds,
                settings.NameForCusumRawThresholds
            ];
        }
    }
}
