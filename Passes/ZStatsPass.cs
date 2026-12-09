using BaselineBuilderNew.AlgorithmSimulation.Pipelines;
using BaselineBuilderNew.Data.ResultObjects;
using BaselineBuilderNew.Passes.Abstractions;
using BaselineBuilderNew.Passes.PassModels;
using MongoLib.Documents;

namespace BaselineBuilderNew.Passes
{
    /// <summary>
    /// Pass 2a: runs Kalman over the new flights and adds their z-scores to the saved ‖z‖² digest and z-score totals.
    /// Returns the cut-off and k over every flight in the baseline.
    /// </summary>
    internal sealed class ZStatsPass : IBaselinePass<ZStatsInput, ZStatsOutput>
    {
        private readonly ZStatsPipeline _pipeline;

        public ZStatsPass(ZStatsPipeline pipeline)
        {
            _pipeline = pipeline;
        }

        public async Task<ZStatsOutput> RunAsync(IReadOnlyList<FlightDocument> newFlights, ZStatsInput input, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            _pipeline.LoadState(input.CutOffState, input.SlackState);
            _pipeline.InitPipeline(input.Noise.Qc, input.Noise.R0, input.Noise.VaryingParameters);

            await _pipeline.BeginSimulationAsync(newFlights);

            ZVectorPercentileResult cutOff = await _pipeline.GetZVectorPercentile();
            CusumSlacksResult slacks = await _pipeline.GetCusumSlacks();

            return new ZStatsOutput(cutOff, slacks, _pipeline.ExportCutOffState(), _pipeline.ExportSlackState());
        }
    }
}
