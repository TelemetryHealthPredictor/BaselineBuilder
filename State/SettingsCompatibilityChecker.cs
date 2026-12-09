using BaselineBuilderNew.State.Abstractions;
using BaselineBuilderNew.State.Model;

namespace BaselineBuilderNew.State
{
    /// <summary>
    /// Compares the saved settings with the current ones field by field. Records compare arrays by reference,
    /// so the arrays are compared element by element.
    /// For now every field must match; which ones really make the saved totals unusable is still to be decided.
    /// </summary>
    internal sealed class SettingsCompatibilityChecker : ISettingsCompatibilityChecker
    {
        public void EnsureCompatible(SettingsSnapshot saved, SettingsSnapshot current)
        {
            List<string> differences = [];

            CompareSequence(differences, nameof(SettingsSnapshot.ParameterNames), saved.ParameterNames, current.ParameterNames);
            CompareSequence(differences, nameof(SettingsSnapshot.CircularParameters), saved.CircularParameters, current.CircularParameters);
            Compare(differences, nameof(SettingsSnapshot.GridMinExponent), saved.GridMinExponent, current.GridMinExponent);
            Compare(differences, nameof(SettingsSnapshot.GridMaxExponent), saved.GridMaxExponent, current.GridMaxExponent);
            Compare(differences, nameof(SettingsSnapshot.GridStep), saved.GridStep, current.GridStep);
            Compare(differences, nameof(SettingsSnapshot.ForgettingFactor), saved.ForgettingFactor, current.ForgettingFactor);
            Compare(differences, nameof(SettingsSnapshot.CusumDriftSize), saved.CusumDriftSize, current.CusumDriftSize);
            Compare(differences, nameof(SettingsSnapshot.CusumThresholdProbability), saved.CusumThresholdProbability, current.CusumThresholdProbability);
            Compare(differences, nameof(SettingsSnapshot.ZTrimQuantile), saved.ZTrimQuantile, current.ZTrimQuantile);
            CompareSequence(differences, nameof(SettingsSnapshot.LadderPercentiles), saved.LadderPercentiles, current.LadderPercentiles);
            Compare(differences, nameof(SettingsSnapshot.TDigestAccuracy), saved.TDigestAccuracy, current.TDigestAccuracy);
            Compare(differences, nameof(SettingsSnapshot.TDigestCompression), saved.TDigestCompression, current.TDigestCompression);
            Compare(differences, nameof(SettingsSnapshot.AlgoLibVersion), saved.AlgoLibVersion, current.AlgoLibVersion);
            Compare(differences, nameof(SettingsSnapshot.StateFormatVersion), saved.StateFormatVersion, current.StateFormatVersion);

            if (differences.Count > 0)
            {
                throw new InvalidOperationException(
                    "The saved state was built with different settings, so it can't be reused. " +
                    "A full rebuild is needed (move State\\ away and run again):" + Environment.NewLine +
                    string.Join(Environment.NewLine, differences));
            }
        }

        private static void Compare<T>(List<string> differences, string name, T saved, T current)
        {
            if (!EqualityComparer<T>.Default.Equals(saved, current))
                differences.Add($"  {name}: saved {saved}, now {current}");
        }

        private static void CompareSequence<T>(List<string> differences, string name, T[] saved, T[] current)
        {
            if (saved.SequenceEqual(current))
                return;

            string added = string.Join(", ", current.Except(saved));
            string removed = string.Join(", ", saved.Except(current));

            differences.Add(added.Length == 0 && removed.Length == 0
                ? $"  {name}: same values in a different order"
                : $"  {name}: added [{added}], removed [{removed}]");
        }
    }
}
