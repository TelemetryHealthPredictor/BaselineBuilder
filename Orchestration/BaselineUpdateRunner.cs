using BaselineBuilderNew.Data;
using BaselineBuilderNew.Flights.Abstractions;
using BaselineBuilderNew.Noise;
using BaselineBuilderNew.Orchestration.Abstractions;
using BaselineBuilderNew.Output;
using BaselineBuilderNew.Output.Abstractions;
using BaselineBuilderNew.Passes.Abstractions;
using BaselineBuilderNew.Passes.PassModels;
using BaselineBuilderNew.State.Abstractions;
using BaselineBuilderNew.State.Model;
using BaselineBuilderNew.Validation.Abstractions;
using Microsoft.Extensions.Logging;
using MongoLib.Documents;

namespace BaselineBuilderNew.Orchestration
{
    internal sealed class BaselineUpdateRunner : IBaselineUpdateRunner
    {
        private readonly SettingsSnapshot _settings;
        private readonly GridDefinition _grid;
        private readonly IFlightSelector _selector;
        private readonly IFlightMarker _flightMarker;
        private readonly IBaselineStateStore _store;
        private readonly ICompletionMarker _completionMarker;
        private readonly ISettingsCompatibilityChecker _checker;

        private readonly IBaselinePass<NoiseInput, NoiseOutput> _noisePass;
        private readonly IBaselinePass<ZStatsInput, ZStatsOutput> _zStatsPass;
        private readonly IBaselinePass<CovarianceInput, CovarianceOutput> _covariancePass;
        private readonly IBaselinePass<MdCusumInput, MdCusumOutput> _mdCusumPass;
        private readonly IBaselinePass<CusumRawInput, CusumRawOutput> _cusumRawPass;

        private readonly IProfileValidator _validator;
        private readonly IRunRecordWriter _runRecordWriter;
        private readonly IVersionArchiver _archiver;
        private readonly IProfileWriter _profileWriter;
        private readonly ILogger<BaselineUpdateRunner> _logger;

        public BaselineUpdateRunner
        (
            SettingsSnapshot settings,
            GridDefinition grid,
            IFlightSelector selector,
            IFlightMarker flightMarker,
            IBaselineStateStore store,
            ICompletionMarker completionMarker,
            ISettingsCompatibilityChecker checker,
            IBaselinePass<NoiseInput, NoiseOutput> noisePass,
            IBaselinePass<ZStatsInput, ZStatsOutput> zStatsPass,
            IBaselinePass<CovarianceInput, CovarianceOutput> covariancePass,
            IBaselinePass<MdCusumInput, MdCusumOutput> mdCusumPass,
            IBaselinePass<CusumRawInput, CusumRawOutput> cusumRawPass,
            IProfileValidator validator,
            IRunRecordWriter runRecordWriter,
            IVersionArchiver archiver,
            IProfileWriter profileWriter,
            ILogger<BaselineUpdateRunner> logger
        )
        {
            _settings = settings;
            _grid = grid;
            _selector = selector;
            _flightMarker = flightMarker;
            _store = store;
            _completionMarker = completionMarker;
            _checker = checker;
            _noisePass = noisePass;
            _zStatsPass = zStatsPass;
            _covariancePass = covariancePass;
            _mdCusumPass = mdCusumPass;
            _cusumRawPass = cusumRawPass;
            _validator = validator;
            _runRecordWriter = runRecordWriter;
            _archiver = archiver;
            _profileWriter = profileWriter;
            _logger = logger;
        }

        public async Task RunAsync(CancellationToken ct)
        {
            DateTime startedAt = DateTime.UtcNow;

            UpdatePlan? plan = _store.Exists()
                ? await PlanUpdateAsync(ct)
                : await PlanFullRebuildAsync(ct);

            if (plan is null)
                return;

            IReadOnlyList<FlightDocument> flights = plan.NewFlights;
            BaselineState saved = plan.Start;
            int newVersion = saved.Version + 1;

            _logger.LogInformation(
                "Adding {FlightCount} flights to version {SavedVersion} to make version {NewVersion}.",
                flights.Count, saved.Version, newVersion);

            NoiseOutput noise = await _noisePass.RunAsync(flights, new NoiseInput(saved.NoiseGrid), ct);
            _logger.LogInformation("Pass 1 done: R and Qc.");

            ZStatsOutput zStats = await _zStatsPass.RunAsync(
                flights, new ZStatsInput(noise.Noise, saved.ZNormCutOff, saved.ZStats), ct);
            _logger.LogInformation("Pass 2a done: ‖z‖² cut-off {CutOff:G6} and k.", zStats.CutOff.Threshold);

            CovarianceOutput covariance = await _covariancePass.RunAsync(
                flights, new CovarianceInput(noise.Noise, zStats.CutOff, saved.Covariance), ct);
            _logger.LogInformation("Pass 2b done: Σ.");

            MdCusumOutput mdCusum = await _mdCusumPass.RunAsync(
                flights,
                new MdCusumInput(noise.Noise, covariance.Covariance, zStats.Slacks, saved.MdThresholds, saved.CusumMaxima),
                ct);
            _logger.LogInformation("Pass 3a done: d² thresholds and h.");

            CusumRawOutput cusumRaw = await _cusumRawPass.RunAsync(
                flights, new CusumRawInput(noise.Noise, zStats.Slacks, mdCusum.Thresholds, saved.CusumRawThresholds), ct);
            _logger.LogInformation("Pass 3b done: cusumRaw thresholds.");

            BaselineProfile profile = new
            (
                noise.Noise.R0,
                noise.Noise.Qc,
                covariance.Covariance,
                zStats.Slacks,
                mdCusum.MdThresholds,
                mdCusum.Thresholds,
                cusumRaw.CusumRawThresholds
            );

            _validator.Validate(profile);

            long[] flightIds = flights.Select(flight => flight.FlightId).ToArray();

            Manifest manifest = saved.Manifest
                .With(plan.MarkedButNotInManifest, newVersion, startedAt)
                .With(flightIds, newVersion, startedAt);

            BaselineState next = new
            (
                newVersion,
                _settings,
                manifest,
                noise.State,
                zStats.SlackState,
                covariance.State,
                mdCusum.CusumMaximaState,
                zStats.CutOffState,
                mdCusum.MdThresholdsState,
                cusumRaw.State
            );

            await _runRecordWriter.WriteAsync(new RunRecord(newVersion, startedAt, flightIds, saved.Version), ct);
            await _archiver.ArchiveCurrentAsync(saved.Version, ct);

            _completionMarker.Delete();
            await _store.SaveAsync(next, ct);
            _profileWriter.Write(profile);
            await _completionMarker.WriteAsync(newVersion, ct);

            _logger.LogInformation("Version {Version} written.", newVersion);

            await _flightMarker.MarkUsedAsync(flightIds, ct);

            _logger.LogInformation("Marked {FlightCount} flights as used for the baseline. Done.", flightIds.Length);
        }

        private async Task<UpdatePlan?> PlanUpdateAsync(CancellationToken ct)
        {
            IReadOnlyList<FlightDocument> candidates = await _selector.GetCandidatesAsync(ct);

            if (candidates.Count == 0)
            {
                _logger.LogInformation("No new Valid flights; nothing to add.");
                return null;
            }

            BaselineState saved = await _store.TryLoadAsync(ct)
                ?? throw new InvalidOperationException("The saved state disappeared while the run was starting.");

            await _completionMarker.EnsureCompleteAsync(saved.Version, ct);
            _checker.EnsureCompatible(saved.Settings, _settings);

            FlightSelection selection = await _selector.SelectAsync(candidates, saved.Manifest, ct);

            if (selection.InManifestButUnmarked.Count > 0)
            {
                _logger.LogInformation(
                    "{FlightCount} flights are in the baseline but weren't marked in Mongo (a run failed after writing). " +
                    "Marking them now; they aren't added again: {FlightIds}",
                    selection.InManifestButUnmarked.Count, string.Join(", ", selection.InManifestButUnmarked));

                await _flightMarker.MarkUsedAsync(selection.InManifestButUnmarked, ct);
            }

            if (selection.MarkedButNotInManifest.Count > 0)
            {
                _logger.LogWarning(
                    "Mongo marks {FlightCount} flights as used that the saved manifest doesn't have " +
                    "(a restore from Versions\\?). They won't be run; the manifest takes them from the database: {FlightIds}",
                    selection.MarkedButNotInManifest.Count, string.Join(", ", selection.MarkedButNotInManifest));
            }

            if (selection.NewFlights.Count == 0)
            {
                _logger.LogInformation("Every unmarked Valid flight is already in the baseline; nothing to add.");
                return null;
            }

            return new UpdatePlan(saved, selection.NewFlights, selection.MarkedButNotInManifest);
        }

        private async Task<UpdatePlan?> PlanFullRebuildAsync(CancellationToken ct)
        {
            IReadOnlyList<FlightDocument> flights = await _selector.GetFullRebuildFlightsAsync(ct);

            if (flights.Count == 0)
            {
                _logger.LogInformation("No saved state and no Valid flights; nothing to build.");
                return null;
            }

            int currentVersion = _archiver.LatestArchivedVersion() is int latest ? latest + 1 : 0;

            _logger.LogInformation("No saved state: full rebuild over {FlightCount} Valid flights.", flights.Count);

            BaselineState emptyState = BaselineState.Empty(_settings, _grid.Count) with { Version = currentVersion };

            return new UpdatePlan(emptyState, flights, []);
        }

        private sealed record UpdatePlan(
            BaselineState Start,
            IReadOnlyList<FlightDocument> NewFlights,
            IReadOnlyList<long> MarkedButNotInManifest);
    }
}
