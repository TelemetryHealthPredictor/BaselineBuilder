namespace BaselineBuilderNew.Output.Abstractions
{
    internal interface IVersionArchiver
    {
        /// <returns>The highest version under Versions\, or null when nothing has been archived.</returns>
        int? LatestArchivedVersion();

        /// <summary>
        /// Copies the current profile CSVs and State\ (the state file and the marker, not the run records)
        /// to Versions\v&lt;currentVersion&gt;. Copies nothing when none of those files exist.
        /// </summary>
        Task ArchiveCurrentAsync(int currentVersion, CancellationToken ct);
    }
}
