namespace BaselineBuilderNew.State.Abstractions
{
    /// <summary>
    /// A calculator whose running totals are saved between runs. Loading the saved totals and then adding the new
    /// flights gives the same totals as adding every flight in one run, so no separate merge step is needed.
    /// </summary>
    internal interface IStatefulCalculator<TState>
    {
        /// <summary>Replaces the current totals with the saved ones.</summary>
        void LoadState(TState state);

        /// <summary>The totals after the new flights were added.</summary>
        TState ExportState();
    }
}
