using System.Text.Json;
using BaselineBuilderNew.IO.Files;
using BaselineBuilderNew.State.Abstractions;
using BaselineBuilderNew.State.Model;

namespace BaselineBuilderNew.State
{
    /// <summary>
    /// Saves the state as one JSON file (digests as base64). NaN or Infinity in a total makes saving throw,
    /// so a broken state is never written.
    /// </summary>
    internal sealed class FileBaselineStateStore : IBaselineStateStore
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = false
        };

        private readonly StatePaths _paths;

        public FileBaselineStateStore(StatePaths paths)
        {
            _paths = paths;
        }

        public bool Exists()
        {
            return File.Exists(_paths.StateFile);
        }

        public async Task<BaselineState?> TryLoadAsync(CancellationToken ct)
        {
            if (!Exists())
                return null;

            await using FileStream stream = File.OpenRead(_paths.StateFile);

            return await JsonSerializer.DeserializeAsync<BaselineState>(stream, JsonOptions, ct)
                ?? throw new InvalidDataException($"'{_paths.StateFile}' is empty.");
        }

        public async Task SaveAsync(BaselineState state, CancellationToken ct)
        {
            await AtomicFile.WriteAsync(_paths.StateFile, async tempPath =>
            {
                await using FileStream stream = File.Create(tempPath);
                await JsonSerializer.SerializeAsync(stream, state, JsonOptions, ct);
            });
        }
    }
}
