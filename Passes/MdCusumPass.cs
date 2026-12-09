using BaselineBuilderNew.AlgorithmSimulation.Pipelines;
using BaselineBuilderNew.Data.ResultObjects;
using BaselineBuilderNew.Passes.Abstractions;
using BaselineBuilderNew.Passes.PassModels;
using MongoLib.Documents;

namespace BaselineBuilderNew.Passes
{
    /// <summary>
    /// Pass 3a: runs Kalman → Mahalanobis + CUSUM over the new flights, adds their d² values to the saved d² digest
    /// and their per-flight CUSUM maxima to the saved totals. Returns the d² ladder and h over every flight.
    /// </summary>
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

            _pipeline.LoadState(input.MdLadderState, input.CusumMaximaState);
            _pipeline.InitPipeline(input.Noise.Qc, input.Noise.R0, input.Covariance, input.Slacks, input.Noise.VaryingParameters);

            await _pipeline.BeginSimulationAsync(newFlights);

            MDPercentilesResult mdLadder = await _pipeline.GetMDPercentiles();
            CusumsPercentilesResult thresholds = await _pipeline.GetCusumPercentiles();

            return new MdCusumOutput(mdLadder, thresholds, _pipeline.ExportMdLadderState(), _pipeline.ExportCusumMaximaState());
        }
    }
}
