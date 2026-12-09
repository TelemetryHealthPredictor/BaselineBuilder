namespace BaselineBuilderNew.Orchestration.Abstractions
{
    internal interface IBaselineUpdateRunner
    {
        /// <summary>Adds the new Valid flights to the baseline and writes the next version, or does nothing if there are none.</summary>
        Task RunAsync(CancellationToken ct);
    }
}
