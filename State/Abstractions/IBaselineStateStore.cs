using BaselineBuilderNew.State.Model;

namespace BaselineBuilderNew.State.Abstractions
{
    internal interface IBaselineStateStore
    {
        bool Exists();

        Task<BaselineState?> TryLoadAsync(CancellationToken ct);

        Task SaveAsync(BaselineState state, CancellationToken ct);
    }
}
