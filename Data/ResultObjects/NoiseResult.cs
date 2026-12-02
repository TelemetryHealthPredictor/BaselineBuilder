namespace BaselineBuilderNew.Data.ResultObjects
{
    internal class NoiseResult
    {
        public required R0Result R0 { get; init; }

        public required QcResult Qc { get; init; }

        public required VaryingParameters VaryingParameters { get; init; }
    }
}
