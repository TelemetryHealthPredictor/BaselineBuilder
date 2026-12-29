namespace BaselineBuilderNew.State.Abstractions
{
    internal interface ICompletionMarker
    {
        Task EnsureCompleteAsync(int stateVersion, CancellationToken ct);

        void Delete();

        Task WriteAsync(int version, CancellationToken ct);
    }
}
