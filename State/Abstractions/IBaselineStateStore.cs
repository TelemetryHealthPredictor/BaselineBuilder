using BaselineBuilderNew.State.Model;

namespace BaselineBuilderNew.State.Abstractions
{
    /// <summary>Saves and loads <see cref="BaselineState"/> between runs.</summary>
    internal interface IBaselineStateStore
    {
        /// <summary>Whether a saved state exists. Doesn't read it. No state means the next run is a full rebuild.</summary>
        bool Exists();

        /// <returns>The saved state, or null when there's none yet.</returns>
        Task<BaselineState?> TryLoadAsync(CancellationToken ct);

        Task SaveAsync(BaselineState state, CancellationToken ct);
    }
}
