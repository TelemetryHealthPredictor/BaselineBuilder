namespace BaselineBuilderNew.Output.Abstractions
{
    internal interface IVersionArchiver
    {
        int? LatestArchivedVersion();

        Task ArchiveCurrentAsync(int currentVersion, CancellationToken ct);
    }
}
