namespace BaselineBuilderNew.State.Model
{
    /// <summary>
    /// Everything one run saves for the next: the running totals of every pass, which flights they include,
    /// and the settings they were computed with. Saved as State\baseline-state.json.
    /// </summary>
    /// <param name="Version">The baseline version these totals belong to. 0 = no flights yet.</param>
    /// <param name="ZStats">z-score totals, for k.</param>
    /// <param name="Covariance">Per-pair totals, for Σ.</param>
    /// <param name="CusumMaxima">Totals of each parameter's per-flight CUSUM maximum, for h.</param>
    /// <param name="ZNormCutOff">The ‖z‖² digest, for the covariance cut-off.</param>
    /// <param name="MdLadder">The d² digest.</param>
    /// <param name="CusumRawLadder">The cusumRaw digest.</param>
    internal sealed record BaselineState(
        int Version,
        SettingsSnapshot Settings,
        Manifest Manifest,
        NoiseGridState NoiseGrid,
        WelfordState ZStats,
        PairCovarianceState Covariance,
        WelfordState CusumMaxima,
        DigestState ZNormCutOff,
        DigestState MdLadder,
        DigestState CusumRawLadder)
    {
        /// <summary>No flights yet: the start of the first build, or of a full rebuild.</summary>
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
