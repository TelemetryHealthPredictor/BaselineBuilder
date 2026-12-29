namespace BaselineBuilderNew.Orchestration.Abstractions
{
    internal interface IBaselineUpdateRunner
    {
        Task RunAsync(CancellationToken ct);
    }
}
