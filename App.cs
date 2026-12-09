using BaselineBuilderNew.Orchestration.Abstractions;
using Microsoft.Extensions.Hosting;

namespace BaselineBuilderNew
{
    /// <summary>Runs one baseline update, then stops the host.</summary>
    internal class App : BackgroundService
    {
        private readonly IBaselineUpdateRunner _runner;
        private readonly IHostApplicationLifetime _lifetime;

        public App(IBaselineUpdateRunner runner, IHostApplicationLifetime lifetime)
        {
            _runner = runner;
            _lifetime = lifetime;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                await _runner.RunAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[App] The baseline update failed: {ex}");
                Environment.ExitCode = 1;
            }
            finally
            {
                _lifetime.StopApplication();
            }
        }
    }
}
