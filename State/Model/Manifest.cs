namespace BaselineBuilderNew.State.Model
{
    /// <summary>
    /// The flights the baseline includes. It decides which flights are new; Mongo's UsedForBaseline flag is
    /// only for querying. It can also list flights that were marked in Mongo but never added to the totals
    /// (after a restore from Versions\), so they aren't run again.
    /// </summary>
    internal sealed record Manifest(IReadOnlyList<ManifestEntry> Entries)
    {
        public static Manifest Empty()
        {
            return new Manifest([]);
        }

        public IReadOnlySet<long> FlightIds()
        {
            return Entries.Select(entry => entry.FlightId).ToHashSet();
        }

        /// <summary>A new manifest with the given flights added.</summary>
        public Manifest With(IEnumerable<long> flightIds, int addedInVersion, DateTime addedAt)
        {
            IEnumerable<ManifestEntry> added = flightIds.Select(id => new ManifestEntry(id, addedInVersion, addedAt));
            return new Manifest([.. Entries, .. added]);
        }
    }

    internal sealed record ManifestEntry(long FlightId, int AddedInVersion, DateTime AddedAt);
}
