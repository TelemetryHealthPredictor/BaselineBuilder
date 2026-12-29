using BaselineBuilderNew.Orchestration.Abstractions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace BaselineBuilderNew
{
    internal class App : BackgroundService
    {
        private readonly IBaselineUpdateRunner _runner;
        private readonly IHostApplicationLifetime _lifetime;
        private readonly ILogger<App> _logger;

        public App(IBaselineUpdateRunner runner, IHostApplicationLifetime lifetime, ILogger<App> logger)
        {
            _runner = runner;
            _lifetime = lifetime;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                await _runner.RunAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "The baseline update failed.");
                Environment.ExitCode = 1;
            }
            finally
            {
                _lifetime.StopApplication();
            }
        }
    }
}
