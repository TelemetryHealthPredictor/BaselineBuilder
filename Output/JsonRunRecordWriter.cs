using System.Text.Json;
using BaselineBuilderNew.IO.Files;
using BaselineBuilderNew.Output.Abstractions;
using BaselineBuilderNew.State;

namespace BaselineBuilderNew.Output
{
    internal sealed class JsonRunRecordWriter : IRunRecordWriter
    {
        private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

        private readonly StatePaths _paths;

        public JsonRunRecordWriter(StatePaths paths)
        {
            _paths = paths;
        }

        public async Task WriteAsync(RunRecord record, CancellationToken ct)
        {
            string path = Path.Combine(_paths.RunsFolder, $"run-{record.Version:D4}.json");

            await AtomicFile.WriteAsync(path, async tempPath =>
            {
                await using FileStream stream = File.Create(tempPath);
                await JsonSerializer.SerializeAsync(stream, record, JsonOptions, ct);
            });
        }
    }
}
