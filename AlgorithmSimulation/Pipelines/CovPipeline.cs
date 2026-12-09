using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks.Dataflow;
using AlgoLib.Data.Result_Objects;
using BaselineBuilderNew.AlgorithmSimulation.AlgorithmHandlers;
using BaselineBuilderNew.Data.ResultObjects;
using BaselineBuilderNew.IO.Input.Abstractions;
using BaselineBuilderNew.State.Model;
using MongoLib.Documents;
using ParameterDataLib;

namespace BaselineBuilderNew.AlgorithmSimulation.Pipelines
{
    internal class CovPipeline : SimulationPipeline
    {
        private readonly KalmanSim _kalmanSim;
        private readonly CovCalculator _covCalculator;

        private R0Result? _r0;
        private QcResult? _qc;
        private VaryingParameters? _varyingParameters;

        private TransformManyBlock<ParameterData[], KalmanFilterResult> _kalmanBlock = null!;
        private ActionBlock<KalmanFilterResult> _covBlock = null!;

        public CovPipeline
        (
            ITelemetrySource source,
            KalmanSim kalmanSim,
            CovCalculator covCalculator
        ) : base(source)
        {
            _kalmanSim = kalmanSim;
            _covCalculator = covCalculator;
        }

        protected override void BuildBlocks()
        {
            _kalmanBlock = new TransformManyBlock<ParameterData[], KalmanFilterResult>
            (
                _kalmanSim.KalmanDelegate,
                _blockOptions
            );

            _covBlock = new ActionBlock<KalmanFilterResult>
            (
                _covCalculator.RecalculateCovariance,
                _blockOptions
            );

            _kalmanBlock.LinkTo(_covBlock, _linkOptions);

            Completion = _covBlock.Completion;
        }

        protected override async Task SendAsync(ParameterData[] batch)
        {
            await _kalmanBlock.SendAsync(batch);
        }

        protected override void InitSimulation(FlightDocument flight)
        {
            if (_r0 is null || _qc is null || _varyingParameters is null)
            {
                throw new NullReferenceException("Pipeline wasn't initialized");
            }

            _kalmanSim.Init(_qc, _r0);
            _covCalculator.StartFlight(_varyingParameters.InFlight(flight.FlightId));
        }

        protected override void SignalCompletion()
        {
            _kalmanBlock.Complete();
        }

        protected override void OnFlightCompleted()
        {
            _covCalculator.EndFlight();
        }


        public void InitPipeline
        (
            QcResult qc,
            R0Result r0,
            ZVectorPercentileResult cutOff,
            VaryingParameters varyingParameters
        )
        {
            _r0 = r0;
            _qc = qc;
            _varyingParameters = varyingParameters;

            // Once for all flights: the cut-off doesn't change between flights
            _covCalculator.Init(cutOff);
        }


        public async Task<CovResult> GetCovarianceMatrix()
        {
            await Completion;

            return _covCalculator.GetCovarianceMatrix();
        }

        /// <summary>Loads the saved covariance totals. Call before the flights are run.</summary>
        public void LoadState(PairCovarianceState state)
        {
            _covCalculator.LoadState(state);
        }

        /// <summary>The covariance totals with the flights that were run added.</summary>
        public PairCovarianceState ExportState()
        {
            return _covCalculator.ExportState();
        }
    }
}
