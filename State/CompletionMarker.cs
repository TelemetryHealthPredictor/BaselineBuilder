using System.Globalization;
using BaselineBuilderNew.IO.Files;
using BaselineBuilderNew.State.Abstractions;

namespace BaselineBuilderNew.State
{
    /// <summary>State\COMPLETE: a text file holding only the version number it belongs to.</summary>
    internal sealed class CompletionMarker : ICompletionMarker
    {
        private readonly StatePaths _paths;

        public CompletionMarker(StatePaths paths)
        {
            _paths = paths;
        }

        public async Task EnsureCompleteAsync(int stateVersion, CancellationToken ct)
        {
            string restoreHint =
                $"The last run didn't finish writing. Restore the profile and State\\ from '{_paths.VersionsFolder}', " +
                "or move State\\ away to run a full rebuild.";

            if (!File.Exists(_paths.CompletionMarkerFile))
            {
                throw new InvalidOperationException($"'{_paths.CompletionMarkerFile}' is missing. {restoreHint}");
            }

            string text = (await File.ReadAllTextAsync(_paths.CompletionMarkerFile, ct)).Trim();

            if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int markerVersion)
                || markerVersion != stateVersion)
            {
                throw new InvalidOperationException(
                    $"'{_paths.CompletionMarkerFile}' holds '{text}', but the state is version {stateVersion}. {restoreHint}");
            }
        }

        public void Delete()
        {
            File.Delete(_paths.CompletionMarkerFile);
        }

        public async Task WriteAsync(int version, CancellationToken ct)
        {
            await AtomicFile.WriteAsync(_paths.CompletionMarkerFile, tempPath =>
                File.WriteAllTextAsync(tempPath, version.ToString(CultureInfo.InvariantCulture), ct));
        }
    }
}
