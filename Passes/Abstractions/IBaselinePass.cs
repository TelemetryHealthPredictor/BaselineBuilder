using MongoLib.Documents;

namespace BaselineBuilderNew.Passes.Abstractions
{
    internal interface IBaselinePass<TInput, TResult>
    {
        Task<TResult> RunAsync(IReadOnlyList<FlightDocument> newFlights, TInput input, CancellationToken ct);
    }
}
