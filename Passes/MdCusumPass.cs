using BaselineBuilderNew.AlgorithmSimulation.Pipelines;
using BaselineBuilderNew.Data.ResultObjects;
using BaselineBuilderNew.Passes.Abstractions;
using BaselineBuilderNew.Passes.PassModels;
using MongoLib.Documents;

namespace BaselineBuilderNew.Passes
{
    internal sealed class MdCusumPass : IBaselinePass<MdCusumInput, MdCusumOutput>
    {
        private readonly MDCusumPipeline _pipeline;

        public MdCusumPass(MDCusumPipeline pipeline)
        {
            _pipeline = pipeline;
        }

        public async Task<MdCusumOutput> RunAsync(IReadOnlyList<FlightDocument> newFlights, MdCusumInput input, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            _pipeline.LoadState(input.MdThresholdsState, input.CusumMaximaState);
            _pipeline.InitPipeline(input.Noise.Qc, input.Noise.R0, input.Covariance, input.Slacks, input.Noise.VaryingParameters);

            await _pipeline.BeginSimulationAsync(newFlights);

            MDPercentilesResult mdThresholds = await _pipeline.GetMDPercentiles();
            CusumsPercentilesResult thresholds = await _pipeline.GetCusumPercentiles();

            return new MdCusumOutput(mdThresholds, thresholds, _pipeline.ExportMdThresholdsState(), _pipeline.ExportCusumMaximaState());
        }
    }
}
