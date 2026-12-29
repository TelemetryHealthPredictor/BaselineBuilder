using System.Text.Json.Serialization;

namespace BaselineBuilderNew.State.Model
{
    internal sealed record BaselineState(
        int Version,
        SettingsSnapshot Settings,
        Manifest Manifest,
        NoiseGridState NoiseGrid,
        WelfordState ZStats,
        PairCovarianceState Covariance,
        WelfordState CusumMaxima,
        DigestState ZNormCutOff,
        [property: JsonPropertyName("MdLadder")] DigestState MdThresholds,
        [property: JsonPropertyName("CusumRawLadder")] DigestState CusumRawThresholds)
    {
        public static BaselineState Empty(SettingsSnapshot settings, int gridPointCount)
        {
            int parameterCount = settings.ParameterNames.Length;

            return new BaselineState
            (
                0,
                settings,
                Manifest.Empty(),
                NoiseGridState.Empty(parameterCount, gridPointCount),
                WelfordState.Empty(parameterCount),
                PairCovarianceState.Empty(parameterCount),
                WelfordState.Empty(parameterCount),
                DigestState.Empty(),
                DigestState.Empty(),
                DigestState.Empty()
            );
        }
    }
}
