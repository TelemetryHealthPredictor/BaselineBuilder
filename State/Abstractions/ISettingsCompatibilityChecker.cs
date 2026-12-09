using BaselineBuilderNew.State.Model;

namespace BaselineBuilderNew.State.Abstractions
{
    internal interface ISettingsCompatibilityChecker
    {
        /// <summary>
        /// Throws, naming every setting that differs, when the saved totals can't be reused with the current settings.
        /// </summary>
        void EnsureCompatible(SettingsSnapshot saved, SettingsSnapshot current);
    }
}
