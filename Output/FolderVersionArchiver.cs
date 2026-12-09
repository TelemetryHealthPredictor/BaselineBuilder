using System.Globalization;
using BaselineBuilderNew.Config.Settings;
using BaselineBuilderNew.Output.Abstractions;
using BaselineBuilderNew.State;
using Microsoft.Extensions.Options;

namespace BaselineBuilderNew.Output
{
    /// <summary>
    /// Keeps each replaced version in Versions\v0006\ (profile CSVs) and Versions\v0006\State\ (state file and marker).
    /// Run records aren't copied: they stay in State\Runs\, which already holds the whole history.
    /// </summary>
    internal sealed class FolderVersionArchiver : IVersionArchiver
    {
        private const string VersionPrefix = "v";

        private readonly StatePaths _paths;
        private readonly IReadOnlyList<string> _profileFileNames;

        public FolderVersionArchiver(StatePaths paths, IOptions<BaselineSettings> options)
        {
            _paths = paths;
            _profileFileNames = ProfileFiles.Names(options.Value);
        }

        public int? LatestArchivedVersion()
        {
            if (!Directory.Exists(_paths.VersionsFolder))
                return null;

            int? latest = null;

            foreach (string folder in Directory.EnumerateDirectories(_paths.VersionsFolder))
            {
                string name = Path.GetFileName(folder);

                if (name.StartsWith(VersionPrefix, StringComparison.Ordinal)
                    && int.TryParse(name.AsSpan(VersionPrefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out int version))
                {
                    latest = Math.Max(latest ?? version, version);
                }
            }

            return latest;
        }

        public Task ArchiveCurrentAsync(int currentVersion, CancellationToken ct)
        {
            List<(string Source, string RelativeTarget)> files = [];

            foreach (string name in _profileFileNames)
            {
                files.Add((Path.Combine(_paths.BaselineFolder, name), name));
            }

            string stateFolderName = Path.GetFileName(_paths.StateFolder);
            files.Add((_paths.StateFile, Path.Combine(stateFolderName, Path.GetFileName(_paths.StateFile))));
            files.Add((_paths.CompletionMarkerFile, Path.Combine(stateFolderName, Path.GetFileName(_paths.CompletionMarkerFile))));

            List<(string Source, string RelativeTarget)> existing = files.Where(file => File.Exists(file.Source)).ToList();

            if (existing.Count == 0)
            {
                Console.WriteLine("[FolderVersionArchiver] No profile or state yet; nothing to archive.");
                return Task.CompletedTask;
            }

            string target = Path.Combine(_paths.VersionsFolder, $"{VersionPrefix}{currentVersion:D4}");

            foreach ((string source, string relativeTarget) in existing)
            {
                ct.ThrowIfCancellationRequested();

                string destination = Path.Combine(target, relativeTarget);
                Directory.CreateDirectory(Path.GetDirectoryName(destination)!);

                // A rerun after a failure before the overwrite archives the same files again
                File.Copy(source, destination, overwrite: true);
            }

            Console.WriteLine($"[FolderVersionArchiver] Archived version {currentVersion} to '{target}'.");
            return Task.CompletedTask;
        }
    }
}
