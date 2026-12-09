using MongoLib.Documents;

namespace BaselineBuilderNew.Passes.Abstractions
{
    /// <summary>
    /// One pass of a baseline update: loads its saved totals, adds the new flights, and returns its values
    /// (which already include the new flights) together with the updated totals.
    /// </summary>
    internal interface IBaselinePass<TInput, TResult>
    {
        Task<TResult> RunAsync(IReadOnlyList<FlightDocument> newFlights, TInput input, CancellationToken ct);
    }
}
