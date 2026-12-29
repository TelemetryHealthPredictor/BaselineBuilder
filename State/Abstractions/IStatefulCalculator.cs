namespace BaselineBuilderNew.State.Abstractions
{
    internal interface IStatefulCalculator<TState>
    {
        void LoadState(TState state);

        TState ExportState();
    }
}
