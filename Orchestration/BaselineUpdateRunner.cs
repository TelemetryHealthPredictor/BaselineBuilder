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
using MongoLib.Documents;

namespace BaselineBuilderNew.Orchestration
{
    /// <summary>
    /// One baseline update: find the new flights, load the saved totals, run the five passes over the new flights only,
    /// check the result, write the next version, and mark the flights in Mongo. No calculations of its own.
    /// With no saved state, the same steps start from empty totals over every Valid flight: a full rebuild.
    /// </summary>
    internal sealed class BaselineUpdateRunner : IBaselineUpdateRunner
    {
        private const string LogPrefix = "[BaselineUpdateRunner]";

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
            IProfileWriter profileWriter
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
        }

        public async Task RunAsync(CancellationToken ct)
        {
            DateTime startedAt = DateTime.UtcNow;

            // Steps 1-3: which flights this run adds, and the totals they're added to.
            // Checking that the state file exists doesn't read it, so Mongo is still asked first.
            UpdatePlan? plan = _store.Exists()
                ? await PlanUpdateAsync(ct)
                : await PlanFullRebuildAsync(ct);

            if (plan is null)
                return;

            IReadOnlyList<FlightDocument> flights = plan.NewFlights;
            BaselineState saved = plan.Start;
            int newVersion = saved.Version + 1;

            Console.WriteLine($"{LogPrefix} Adding {flights.Count} flights to version {saved.Version} to make version {newVersion}.");

            // Step 4: the five passes, each over the new flights only. Each pass's values already include the new flights.
            NoiseOutput noise = await _noisePass.RunAsync(flights, new NoiseInput(saved.NoiseGrid), ct);
            Console.WriteLine($"{LogPrefix} Pass 1 done: R and Qc.");

            ZStatsOutput zStats = await _zStatsPass.RunAsync(
                flights, new ZStatsInput(noise.Noise, saved.ZNormCutOff, saved.ZStats), ct);
            Console.WriteLine($"{LogPrefix} Pass 2a done: ‖z‖² cut-off {zStats.CutOff.Threshold:G6} and k.");

            CovarianceOutput covariance = await _covariancePass.RunAsync(
                flights, new CovarianceInput(noise.Noise, zStats.CutOff, saved.Covariance), ct);
            Console.WriteLine($"{LogPrefix} Pass 2b done: Σ.");

            MdCusumOutput mdCusum = await _mdCusumPass.RunAsync(
                flights,
                new MdCusumInput(noise.Noise, covariance.Covariance, zStats.Slacks, saved.MdLadder, saved.CusumMaxima),
                ct);
            Console.WriteLine($"{LogPrefix} Pass 3a done: d² ladder and h.");

            CusumRawOutput cusumRaw = await _cusumRawPass.RunAsync(
                flights, new CusumRawInput(noise.Noise, zStats.Slacks, mdCusum.Thresholds, saved.CusumRawLadder), ct);
            Console.WriteLine($"{LogPrefix} Pass 3b done: cusumRaw ladder.");

            // Step 5: nothing is written if the profile is wrong
            BaselineProfile profile = new
            (
                noise.Noise.R0,
                noise.Noise.Qc,
                covariance.Covariance,
                zStats.Slacks,
                mdCusum.MdLadder,
                mdCusum.Thresholds,
                cusumRaw.CusumRawLadder
            );

            _validator.Validate(profile);

            // Step 6: the next state. The manifest also takes the flights Mongo marks but the manifest lacked.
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
                mdCusum.MdLadderState,
                cusumRaw.State
            );

            // Step 7: run record -> back up the current version -> overwrite -> completion marker.
            // The state is written before the CSVs, so a state that can't be saved (NaN) stops the run
            // before THP's files change.
            await _runRecordWriter.WriteAsync(new RunRecord(newVersion, startedAt, flightIds, saved.Version), ct);
            await _archiver.ArchiveCurrentAsync(saved.Version, ct);

            _completionMarker.Delete();
            await _store.SaveAsync(next, ct);
            _profileWriter.Write(profile);
            await _completionMarker.WriteAsync(newVersion, ct);

            Console.WriteLine($"{LogPrefix} Version {newVersion} written.");

            // Step 8: the manifest already holds these flights, so a failure here is repaired by the next run
            await _flightMarker.MarkUsedAsync(flightIds, ct);

            Console.WriteLine($"{LogPrefix} Marked {flightIds.Length} flights as used for the baseline. Done.");
        }

        /// <summary>A normal run: Mongo first, then the saved state, then the manifest.</summary>
        private async Task<UpdatePlan?> PlanUpdateAsync(CancellationToken ct)
        {
            IReadOnlyList<FlightDocument> candidates = await _selector.GetCandidatesAsync(ct);

            if (candidates.Count == 0)
            {
                Console.WriteLine($"{LogPrefix} No new Valid flights; nothing to add.");
                return null;
            }

            BaselineState saved = await _store.TryLoadAsync(ct)
                ?? throw new InvalidOperationException("The saved state disappeared while the run was starting.");

            await _completionMarker.EnsureCompleteAsync(saved.Version, ct);
            _checker.EnsureCompatible(saved.Settings, _settings);

            FlightSelection selection = await _selector.SelectAsync(candidates, saved.Manifest, ct);

            if (selection.InManifestButUnmarked.Count > 0)
            {
                Console.WriteLine(
                    $"{LogPrefix} {selection.InManifestButUnmarked.Count} flights are in the baseline but weren't marked in Mongo " +
                    $"(a run failed after writing). Marking them now; they aren't added again: " +
                    string.Join(", ", selection.InManifestButUnmarked));

                await _flightMarker.MarkUsedAsync(selection.InManifestButUnmarked, ct);
            }

            if (selection.MarkedButNotInManifest.Count > 0)
            {
                Console.WriteLine(
                    $"{LogPrefix} Warning: Mongo marks {selection.MarkedButNotInManifest.Count} flights as used that the saved " +
                    "manifest doesn't have (a restore from Versions\\?). They won't be run; the manifest takes them from the database: " +
                    string.Join(", ", selection.MarkedButNotInManifest));
            }

            if (selection.NewFlights.Count == 0)
            {
                Console.WriteLine($"{LogPrefix} Every unmarked Valid flight is already in the baseline; nothing to add.");
                return null;
            }

            return new UpdatePlan(saved, selection.NewFlights, selection.MarkedButNotInManifest);
        }

        /// <summary>
        /// No saved state: every Valid flight, from empty totals. The version continues after the highest archived one,
        /// so the profile now in the folder is archived under its own number and no archive is overwritten.
        /// </summary>
        private async Task<UpdatePlan?> PlanFullRebuildAsync(CancellationToken ct)
        {
            IReadOnlyList<FlightDocument> flights = await _selector.GetFullRebuildFlightsAsync(ct);

            if (flights.Count == 0)
            {
                Console.WriteLine($"{LogPrefix} No saved state and no Valid flights; nothing to build.");
                return null;
            }

            int currentVersion = _archiver.LatestArchivedVersion() is int latest ? latest + 1 : 0;

            Console.WriteLine($"{LogPrefix} No saved state: full rebuild over {flights.Count} Valid flights.");

            BaselineState emptyState = BaselineState.Empty(_settings, _grid.Count) with { Version = currentVersion };

            return new UpdatePlan(emptyState, flights, []);
        }

        /// <param name="Start">The totals the new flights are added to.</param>
        private sealed record UpdatePlan(
            BaselineState Start,
            IReadOnlyList<FlightDocument> NewFlights,
            IReadOnlyList<long> MarkedButNotInManifest);
    }
}
