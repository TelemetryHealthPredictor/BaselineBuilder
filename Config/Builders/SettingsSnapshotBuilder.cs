using AlgoLib.Algorithms.Implementations;
using BaselineBuilderNew.Config.Settings;
using BaselineBuilderNew.Data.BaselineData;
using BaselineBuilderNew.State.Model;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ThpUtils.Naming;

namespace BaselineBuilderNew.Config.Builders
{
    /// <summary>Gathers the current settings the saved totals depend on into one <see cref="SettingsSnapshot"/>.</summary>
    internal static class SettingsSnapshotBuilder
    {
        public static SettingsSnapshot Build(IServiceProvider provider)
        {
            NamingData naming = provider.GetRequiredService<NamingData>();
            GridSettings grid = provider.GetRequiredService<IOptions<GridSettings>>().Value;
            KalmanData kalman = provider.GetRequiredService<KalmanData>();
            CusumData cusum = provider.GetRequiredService<CusumData>();

            return new SettingsSnapshot
            (
                (string[])naming.ParameterNames.Clone(),
                [.. naming.CircularParameters.Order(StringComparer.Ordinal)],
                grid.MinExponent,
                grid.MaxExponent,
                grid.Step,
                kalman.ForgettingFactor,
                cusum.DriftSize,
                cusum.ThresholdProbability,
                BaselineConstants.ZTrimQuantile,
                (double[])BaselineConstants.LadderPercentiles.Clone(),
                BaselineConstants.TDigestAccuracy,
                BaselineConstants.TDigestCompression,
                GetAlgoLibVersion(),
                BaselineConstants.StateFormatVersion
            );
        }

        // AlgoLib sets <Version> in its csproj, so the assembly version follows the package version
        private static string GetAlgoLibVersion()
        {
            return typeof(KalmanFilter).Assembly.GetName().Version?.ToString()
                ?? throw new InvalidOperationException("AlgoLib's assembly has no version.");
        }
    }
}
