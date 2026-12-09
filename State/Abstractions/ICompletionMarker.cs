namespace BaselineBuilderNew.State.Abstractions
{
    /// <summary>
    /// Shows whether the last run finished writing. It's deleted before anything is overwritten and written last,
    /// holding the version just written, so a run that failed halfway leaves no marker (or an old one).
    /// </summary>
    internal interface ICompletionMarker
    {
        /// <summary>Throws when the saved state's run didn't finish: no marker, or a marker for another version.</summary>
        Task EnsureCompleteAsync(int stateVersion, CancellationToken ct);

        void Delete();

        Task WriteAsync(int version, CancellationToken ct);
    }
}
