using AlgoLib.Algorithms.Abstractions;
using AlgoLib.Algorithms.Implementations;
using BaselineBuilderNew.AlgorithmSimulation.AlgorithmHandlers;
using BaselineBuilderNew.AlgorithmSimulation.Calculators;
using BaselineBuilderNew.AlgorithmSimulation.Pipelines;
using BaselineBuilderNew.Config.Builders;
using BaselineBuilderNew.Config.Settings;
using BaselineBuilderNew.Flights;
using BaselineBuilderNew.Flights.Abstractions;
using BaselineBuilderNew.IO.Input.Abstractions;
using BaselineBuilderNew.IO.Input.Implementations;
using BaselineBuilderNew.Noise;
using BaselineBuilderNew.Orchestration;
using BaselineBuilderNew.Orchestration.Abstractions;
using BaselineBuilderNew.Output;
using BaselineBuilderNew.Output.Abstractions;
using BaselineBuilderNew.Passes;
using BaselineBuilderNew.Passes.Abstractions;
using BaselineBuilderNew.Passes.PassModels;
using BaselineBuilderNew.State;
using BaselineBuilderNew.State.Abstractions;
using BaselineBuilderNew.Validation;
using BaselineBuilderNew.Validation.Abstractions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ThpUtils.Naming;

namespace BaselineBuilderNew.Build
{
    /// <summary>The builder's registrations, one group per area. Everything is a singleton: the run happens once.</summary>
    internal static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddBuilderSettings(this IServiceCollection services, IConfiguration configuration)
        {
            services.Configure<BaselineSettings>(configuration.GetSection(nameof(BaselineSettings)));
            services.Configure<GridSettings>(configuration.GetSection(nameof(GridSettings)));
            services.Configure<StateSettings>(configuration.GetSection(nameof(StateSettings)));

            services.AddSingleton(BaselineDataBuilder.BuildKalmanData);
            services.AddSingleton(BaselineDataBuilder.BuildCusumData);
            services.AddSingleton(SettingsSnapshotBuilder.Build);

            return services;
        }

        public static IServiceCollection AddFlightSelection(this IServiceCollection services)
        {
            // One reader, resolved through each interface: the packet reading position lives in it
            services.AddSingleton<MongoDBReader>();
            services.AddSingleton<IFlightRepository>(sp => sp.GetRequiredService<MongoDBReader>());
            services.AddSingleton<ITelemetrySource>(sp => sp.GetRequiredService<MongoDBReader>());

            services.AddSingleton<IFlightSelector, NewValidFlightSelector>();
            services.AddSingleton<IFlightMarker, MongoFlightMarker>();

            return services;
        }

        public static IServiceCollection AddStatePersistence(this IServiceCollection services)
        {
            services.AddSingleton<StatePaths>();
            services.AddSingleton<IBaselineStateStore, FileBaselineStateStore>();
            services.AddSingleton<ICompletionMarker, CompletionMarker>();
            services.AddSingleton<ISettingsCompatibilityChecker, SettingsCompatibilityChecker>();

            return services;
        }

        public static IServiceCollection AddPasses(this IServiceCollection services)
        {
            // Pass 1: the grid noise fit
            services.AddSingleton(sp => new GridDefinition(sp.GetRequiredService<IOptions<GridSettings>>().Value));
            services.AddSingleton<ReadingsLoader>();
            services.AddSingleton<GridLikelihoodRunner>();
            services.AddSingleton<GridMinimumFinder>();
            services.AddSingleton<NoiseGridCalculator>();
            services.AddSingleton<IBaselinePass<NoiseInput, NoiseOutput>, NoisePass>();

            // Passes 2-3: algorithms, their simulation handlers, calculators and pipelines
            services.AddSingleton<IKalmanFilter, KalmanFilter>();
            services.AddSingleton<IMahalanobis, Mahalanobis>();
            services.AddSingleton<ICusum, Cusum>();

            services.AddSingleton<KalmanSim>();
            services.AddSingleton<MahalanobisSim>();
            services.AddSingleton<CusumSim>();

            services.AddSingleton(sp => new CovCalculator(sp.GetRequiredService<NamingData>().ParameterNames.Length));
            // Two separate ladders, each with its own saved digest
            services.AddKeyedSingleton<PercentilesCalculator>(PercentilesCalculatorKeys.Md);
            services.AddKeyedSingleton<PercentilesCalculator>(PercentilesCalculatorKeys.CusumRaw);
            services.AddSingleton<CusumThresholdsCalculator>();
            services.AddSingleton<ZVectorPercentileCalculator>();
            services.AddSingleton<CusumSlackCalculator>();

            services.AddSingleton<ZStatsPipeline>();
            services.AddSingleton<CovPipeline>();
            services.AddSingleton<MDCusumPipeline>();
            services.AddSingleton<CusumRawPipeline>();

            // Each pass wraps one pipeline, which alone handles its calculators
            services.AddSingleton<IBaselinePass<ZStatsInput, ZStatsOutput>, ZStatsPass>();
            services.AddSingleton<IBaselinePass<CovarianceInput, CovarianceOutput>, CovariancePass>();
            services.AddSingleton<IBaselinePass<MdCusumInput, MdCusumOutput>, MdCusumPass>();
            services.AddSingleton<IBaselinePass<CusumRawInput, CusumRawOutput>, CusumRawPass>();

            return services;
        }

        public static IServiceCollection AddOutput(this IServiceCollection services)
        {
            services.AddSingleton<IProfileValidator, LadderValidator>();
            services.AddSingleton<IRunRecordWriter, JsonRunRecordWriter>();
            services.AddSingleton<IVersionArchiver, FolderVersionArchiver>();
            services.AddSingleton<IProfileWriter, ProfileCsvWriter>();

            return services;
        }

        public static IServiceCollection AddOrchestration(this IServiceCollection services)
        {
            services.AddSingleton<IBaselineUpdateRunner, BaselineUpdateRunner>();
            services.AddHostedService<App>();

            return services;
        }
    }
}
