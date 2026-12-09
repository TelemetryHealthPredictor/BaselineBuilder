namespace BaselineBuilderNew.AlgorithmSimulation.Calculators
{
    /// <summary>The DI keys of the two <see cref="PercentilesCalculator"/> instances.</summary>
    internal static class PercentilesCalculatorKeys
    {
        /// <summary>The d² ladder, filled by MDCusumPipeline.</summary>
        public const string Md = "md";

        /// <summary>The cusumRaw ladder, filled by CusumRawPipeline.</summary>
        public const string CusumRaw = "cusumRaw";
    }
}
