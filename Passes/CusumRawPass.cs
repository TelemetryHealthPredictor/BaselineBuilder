using BaselineBuilderNew.AlgorithmSimulation.Pipelines;
using BaselineBuilderNew.Data.ResultObjects;
using BaselineBuilderNew.Passes.Abstractions;
using BaselineBuilderNew.Passes.PassModels;
using MongoLib.Documents;

namespace BaselineBuilderNew.Passes
{
    internal sealed class CusumRawPass : IBaselinePass<CusumRawInput, CusumRawOutput>
    {
        private readonly CusumRawPipeline _pipeline;

        public CusumRawPass(CusumRawPipeline pipeline)
        {
            _pipeline = pipeline;
        }

        public async Task<CusumRawOutput> RunAsync(IReadOnlyList<FlightDocument> newFlights, CusumRawInput input, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            _pipeline.LoadState(input.State);
            _pipeline.InitPipeline(input.Noise.Qc, input.Noise.R0, input.Slacks, input.Thresholds);

            await _pipeline.BeginSimulationAsync(newFlights);

            CusumRawPercentilesResult thresholds = await _pipeline.GetCusumRawThresholds();

            return new CusumRawOutput(thresholds, _pipeline.ExportState());
        }
    }
}
