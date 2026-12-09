using BaselineBuilderNew.Data.ResultObjects;
using BaselineBuilderNew.State.Model;

namespace BaselineBuilderNew.Passes.PassModels
{
    /// <param name="State">The saved grid sums, or <see cref="NoiseGridState.Empty"/> for the first build.</param>
    internal sealed record NoiseInput(NoiseGridState State);

    /// <param name="Noise">R, Qc, and which parameters vary in each new flight.</param>
    /// <param name="State">The grid sums with the new flights added.</param>
    internal sealed record NoiseOutput(NoiseResult Noise, NoiseGridState State);
}
