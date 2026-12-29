using BaselineBuilderNew.State.Model;

namespace BaselineBuilderNew.State.Abstractions
{
    internal interface ISettingsCompatibilityChecker
    {
        void EnsureCompatible(SettingsSnapshot saved, SettingsSnapshot current);
    }
}
