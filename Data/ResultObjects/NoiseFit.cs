namespace BaselineBuilderNew.Data.ResultObjects
{
    /// <summary>The R and Qc fitted for one parameter. A lower cost means a better fit.</summary>
    internal readonly record struct NoiseFit(double R, double Qc, double Cost)
    {
        /// <summary>
        /// The best Qc / R was at the edge of the search range, so R and Qc depend on where that edge is.
        /// </summary>
        public bool IsAtSearchLimit { get; init; }
    }
}
