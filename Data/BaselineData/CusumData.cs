namespace BaselineBuilderNew.Data.BaselineData
{
    internal class CusumData
    {
        /// <summary>
        /// Drift size δ to catch, in standard deviations. Each parameter's slack is k = δ × its z-score std.
        /// </summary>
        public double DriftSize { get; set; }

        /// <summary>
        /// p: the share of normal flights in which a parameter's highest CUSUM should stay below its threshold h.
        /// Applies to each parameter separately. Above 0 and below 1.
        /// </summary>
        public double ThresholdProbability { get; set; }
    }
}
