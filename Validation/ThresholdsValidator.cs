using BaselineBuilderNew.Data;
using BaselineBuilderNew.Validation.Abstractions;

namespace BaselineBuilderNew.Validation
{
    internal sealed class ThresholdsValidator : IProfileValidator
    {
        public void Validate(BaselineProfile profile)
        {
            List<string> problems = [];

            CheckThresholds(problems, "d² thresholds", profile.MdThresholds.Thresholds);
            CheckThresholds(problems, "cusumRaw thresholds", profile.CusumRawThresholds.Thresholds);

            if (problems.Count > 0)
            {
                throw new InvalidDataException(
                    "The new profile wasn't written:" + Environment.NewLine + string.Join(Environment.NewLine, problems));
            }
        }

        private static void CheckThresholds(List<string> problems, string name, double[] thresholds)
        {
            for (int i = 0; i < thresholds.Length; i++)
            {
                if (!double.IsFinite(thresholds[i]))
                    problems.Add($"  {name}: threshold {i} is {thresholds[i]}.");
                else if (thresholds[i] < 0)
                    problems.Add($"  {name}: threshold {i} is below 0 ({thresholds[i]}).");

                if (i > 0 && thresholds[i] < thresholds[i - 1])
                    problems.Add($"  {name}: threshold {i} ({thresholds[i]}) is below threshold {i - 1} ({thresholds[i - 1]}).");
            }
        }
    }
}
