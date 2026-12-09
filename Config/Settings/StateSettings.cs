namespace BaselineBuilderNew.Config.Settings
{
    /// <summary>
    /// Where the saved state, run records and old versions live, inside <see cref="BaselineSettings.BaselineFolderPath"/>.
    /// </summary>
    internal class StateSettings
    {
        public string StateFolderName { get; set; } = string.Empty;
        public string StateFileName { get; set; } = string.Empty;
        public string CompletionMarkerFileName { get; set; } = string.Empty;
        public string RunsFolderName { get; set; } = string.Empty;
        public string VersionsFolderName { get; set; } = string.Empty;
    }
}
