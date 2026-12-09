namespace BaselineBuilderNew.IO.Files
{
    /// <summary>
    /// Writes a file to "&lt;path&gt;.tmp" and then moves it over the real path, so a crash never leaves a half-written file.
    /// </summary>
    internal static class AtomicFile
    {
        public static void Write(string path, Action<string> writeTo)
        {
            string? directory = Path.GetDirectoryName(Path.GetFullPath(path));

            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            string tempPath = path + ".tmp";

            writeTo(tempPath);
            File.Move(tempPath, path, overwrite: true);
        }

        public static async Task WriteAsync(string path, Func<string, Task> writeTo)
        {
            string? directory = Path.GetDirectoryName(Path.GetFullPath(path));

            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            string tempPath = path + ".tmp";

            await writeTo(tempPath);
            File.Move(tempPath, path, overwrite: true);
        }
    }
}
