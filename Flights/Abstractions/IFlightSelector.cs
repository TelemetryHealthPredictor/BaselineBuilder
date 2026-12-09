using BaselineBuilderNew.State.Model;
using MongoLib.Documents;

namespace BaselineBuilderNew.Flights.Abstractions
{
    /// <summary>Decides which flights a run adds, and where Mongo's flags and the manifest disagree.</summary>
    internal interface IFlightSelector
    {
        /// <summary>Valid flights not marked as used, oldest first. Empty means there's nothing to add.</summary>
        Task<IReadOnlyList<FlightDocument>> GetCandidatesAsync(CancellationToken ct);

        /// <summary>Every Valid flight, oldest first, whatever its flag: a full rebuild.</summary>
        Task<IReadOnlyList<FlightDocument>> GetFullRebuildFlightsAsync(CancellationToken ct);

        /// <summary>Splits the candidates against the saved manifest and finds flights Mongo marks but the manifest lacks.</summary>
        Task<FlightSelection> SelectAsync(IReadOnlyList<FlightDocument> candidates, Manifest manifest, CancellationToken ct);
    }

    /// <param name="NewFlights">Candidates not in the manifest, oldest first: the flights this run adds.</param>
    /// <param name="InManifestButUnmarked">
    /// Candidates already in the manifest: a run failed between writing and marking them. They're marked, not added again.
    /// </param>
    /// <param name="MarkedButNotInManifest">
    /// Flights Mongo marks as used that the manifest lacks (after a restore from Versions\). Mongo wins: they go into
    /// the manifest without being run.
    /// </param>
    internal sealed record FlightSelection(
        IReadOnlyList<FlightDocument> NewFlights,
        IReadOnlyList<long> InManifestButUnmarked,
        IReadOnlyList<long> MarkedButNotInManifest);
}
