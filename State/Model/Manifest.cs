namespace BaselineBuilderNew.State.Model
{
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

        public Manifest With(IEnumerable<long> flightIds, int addedInVersion, DateTime addedAt)
        {
            IEnumerable<ManifestEntry> added = flightIds.Select(id => new ManifestEntry(id, addedInVersion, addedAt));
            return new Manifest([.. Entries, .. added]);
        }
    }

    internal sealed record ManifestEntry(long FlightId, int AddedInVersion, DateTime AddedAt);
}
