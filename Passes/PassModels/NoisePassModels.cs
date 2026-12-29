using BaselineBuilderNew.Data.ResultObjects;
using BaselineBuilderNew.State.Model;

namespace BaselineBuilderNew.Passes.PassModels
{
    internal sealed record NoiseInput(NoiseGridState State);

    internal sealed record NoiseOutput(NoiseResult Noise, NoiseGridState State);
}
