using System.Text.Json.Serialization;

namespace BaselineBuilderNew.State.Model
{
    internal sealed record SettingsSnapshot(
        string[] ParameterNames,
        string[] CircularParameters,
        double GridMinExponent,
        double GridMaxExponent,
        double GridStep,
        double ForgettingFactor,
        double CusumDriftSize,
        double CusumThresholdProbability,
        double ZTrimQuantile,
        [property: JsonPropertyName("LadderPercentiles")] double[] ThresholdPercentiles,
        double TDigestAccuracy,
        double TDigestCompression,
        string AlgoLibVersion,
        int StateFormatVersion);
}
