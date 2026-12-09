using MongoLib.Documents;

namespace BaselineBuilderNew.IO.Input.Abstractions
{
    /// <summary>
    /// Finds the flights the baseline can be built from. Every list is oldest first: the incremental baseline adds
    /// flights in that order, so a rerun over the same data gives the same result.
    /// </summary>
    internal interface IFlightRepository
    {
        /// <summary>Valid flights that haven't been added to the baseline yet.</summary>
        Task<IReadOnlyList<FlightDocument>> GetValidUnusedFlightsAsync(CancellationToken ct);

        /// <summary>Valid flights marked as already in the baseline.</summary>
        Task<IReadOnlyList<FlightDocument>> GetValidUsedFlightsAsync(CancellationToken ct);

        /// <summary>Every Valid flight, whatever its flag: the flights of a full rebuild.</summary>
        Task<IReadOnlyList<FlightDocument>> GetAllValidFlightsAsync(CancellationToken ct);
    }
}
