using BaselineBuilderNew.Config.Settings;
using Microsoft.Extensions.Options;

namespace BaselineBuilderNew.State
{
    /// <summary>The full paths of the state folder's files, built once from the settings.</summary>
    internal sealed class StatePaths
    {
        public string BaselineFolder { get; }
        public string StateFolder { get; }
        public string StateFile { get; }
        public string CompletionMarkerFile { get; }
        public string RunsFolder { get; }
        public string VersionsFolder { get; }

        public StatePaths(IOptions<BaselineSettings> baselineOptions, IOptions<StateSettings> stateOptions)
        {
            BaselineSettings baseline = baselineOptions.Value;
            StateSettings state = stateOptions.Value;

            BaselineFolder = baseline.BaselineFolderPath;
            StateFolder = Path.Combine(BaselineFolder, state.StateFolderName);
            StateFile = Path.Combine(StateFolder, state.StateFileName);
            CompletionMarkerFile = Path.Combine(StateFolder, state.CompletionMarkerFileName);
            RunsFolder = Path.Combine(StateFolder, state.RunsFolderName);
            VersionsFolder = Path.Combine(BaselineFolder, state.VersionsFolderName);
        }
    }
}
