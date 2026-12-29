using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks.Dataflow;
using BaselineBuilderNew.IO.Input.Abstractions;
using MongoLib.Documents;
using ParameterDataLib;

namespace BaselineBuilderNew.AlgorithmSimulation.Pipelines
{
    internal abstract class SimulationPipeline
    {
        protected readonly ITelemetrySource _source;

        protected readonly ExecutionDataflowBlockOptions _blockOptions;
        protected readonly DataflowLinkOptions _linkOptions;

        protected Task Completion { get; set; } = Task.CompletedTask;

        protected SimulationPipeline(ITelemetrySource source)
        {
            _source = source;

            _blockOptions = new ExecutionDataflowBlockOptions()
            {
                MaxDegreeOfParallelism = 1
            };

            _linkOptions = new DataflowLinkOptions()
            {
                PropagateCompletion = true
            };
        }

        public async Task BeginSimulationAsync(IReadOnlyList<FlightDocument> flights)
        {
            foreach (FlightDocument flight in flights)
            {
                BuildBlocks();

                InitSimulation(flight);

                IReadOnlyList<ParameterData[]> batches = await _source.GetInitialPacketsAsync(flight);

                while (batches.Count > 0)
                {
                    foreach (ParameterData[] batch in batches)
                    {
                        await SendAsync(batch);
                    }

                    batches = await _source.GetNextPacketsAsync();
                }

                SignalCompletion();

                try
                {
                    await Completion;
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException($"Simulation failed on flight {flight.FlightId}", ex);
                }

                OnFlightCompleted();
            }
        }

        protected virtual void OnFlightCompleted() { }

        protected abstract void BuildBlocks();

        protected abstract Task SendAsync(ParameterData[] batch);

        protected abstract void InitSimulation(FlightDocument flight);

        protected abstract void SignalCompletion();
    }
}
