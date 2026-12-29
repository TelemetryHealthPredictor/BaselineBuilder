namespace BaselineBuilderNew.Data.ResultObjects
{
    internal readonly record struct NoiseFit(double R, double Qc, double Cost)
    {
        public bool IsAtSearchLimit { get; init; }
    }
}
