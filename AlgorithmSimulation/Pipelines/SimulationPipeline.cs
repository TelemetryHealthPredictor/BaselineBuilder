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

        // Completion of the blocks built for the current flight; reassigned by BuildBlocks for every flight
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

        /// <summary>Runs the given flights through the pipeline, one at a time, in the given order.</summary>
        public async Task BeginSimulationAsync(IReadOnlyList<FlightDocument> flights)
        {
            foreach (FlightDocument flight in flights)
            {
                // A completed dataflow block can't be reused, so every flight gets new blocks
                BuildBlocks();

                // Safe to reset the algorithms here: the previous flight's blocks have fully drained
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

                // Barrier: wait until every block in the chain has processed this flight,
                // so the next flight's InitSimulation can't reset state that is still in use
                try
                {
                    await Completion;
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException($"Simulation failed on flight {flight.FlightId}", ex);
                }

                // Every frame of this flight has been processed, so per-flight results are complete
                OnFlightCompleted();
            }
        }

        /// <summary>
        /// Called once per flight, after all of the flight's frames have drained through the pipeline.
        /// </summary>
        protected virtual void OnFlightCompleted() { }

        /// <summary>
        /// Creates and links a new set of dataflow blocks and sets <see cref="Completion"/>.
        /// Called once per flight, before <see cref="InitSimulation"/>.
        /// </summary>
        protected abstract void BuildBlocks();

        protected abstract Task SendAsync(ParameterData[] batch);

        /// <summary>
        /// Resets the algorithms and gets the calculators ready for the flight.
        /// Called once per flight, before any of its frames are sent.
        /// </summary>
        protected abstract void InitSimulation(FlightDocument flight);

        protected abstract void SignalCompletion();
    }
}
