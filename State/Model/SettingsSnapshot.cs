namespace BaselineBuilderNew.State.Model
{
    /// <summary>
    /// Everything the saved totals were computed with. Saved with the state and compared with the current settings
    /// by <see cref="Abstractions.ISettingsCompatibilityChecker"/> before the totals are reused.
    /// </summary>
    /// <param name="ParameterNames">The monitored parameters, in order (variable_names.csv).</param>
    /// <param name="CircularParameters">The angle parameters, sorted by name (circular_variables.csv).</param>
    /// <param name="AlgoLibVersion">Stands in for AlgoLib's constants: the Qc limits and the settling rule.</param>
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
        double[] LadderPercentiles,
        double TDigestAccuracy,
        double TDigestCompression,
        string AlgoLibVersion,
        int StateFormatVersion);
}
