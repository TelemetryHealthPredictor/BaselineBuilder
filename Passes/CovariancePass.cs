using BaselineBuilderNew.AlgorithmSimulation.Pipelines;
using BaselineBuilderNew.Data.ResultObjects;
using BaselineBuilderNew.Passes.Abstractions;
using BaselineBuilderNew.Passes.PassModels;
using MongoLib.Documents;

namespace BaselineBuilderNew.Passes
{
    /// <summary>
    /// Pass 2b: runs Kalman over the new flights, trims their z-vectors with this run's cut-off, and adds them
    /// to the saved pair totals. Returns Σ over every flight in the baseline.
    /// </summary>
    internal sealed class CovariancePass : IBaselinePass<CovarianceInput, CovarianceOutput>
    {
        private readonly CovPipeline _pipeline;

        public CovariancePass(CovPipeline pipeline)
        {
            _pipeline = pipeline;
        }

        public async Task<CovarianceOutput> RunAsync(IReadOnlyList<FlightDocument> newFlights, CovarianceInput input, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            _pipeline.LoadState(input.State);
            _pipeline.InitPipeline(input.Noise.Qc, input.Noise.R0, input.CutOff, input.Noise.VaryingParameters);

            await _pipeline.BeginSimulationAsync(newFlights);

            CovResult covariance = await _pipeline.GetCovarianceMatrix();

            return new CovarianceOutput(covariance, _pipeline.ExportState());
        }
    }
}
