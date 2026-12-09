namespace BaselineBuilderNew.Config.Settings
{
    /// <summary>
    /// The fixed grid of Qc / R ratios the noise fit is graded at, in log10(Qc / R).
    /// Part of the saved state: changing it means the saved grid sums can't be used.
    /// </summary>
    internal class GridSettings
    {
        public double MinExponent { get; set; }
        public double MaxExponent { get; set; }
        public double Step { get; set; }
    }
}
