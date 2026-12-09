using BaselineBuilderNew.Data;
using BaselineBuilderNew.Validation.Abstractions;

namespace BaselineBuilderNew.Validation
{
    /// <summary>
    /// Both ladders (d² and cusumRaw): every anchor is a number, none is below 0, and they never decrease
    /// from the first to the last. Σ isn't checked here: CovCalculator already stops if it isn't positive definite.
    /// </summary>
    internal sealed class LadderValidator : IProfileValidator
    {
        public void Validate(BaselineProfile profile)
        {
            List<string> problems = [];

            CheckLadder(problems, "d² ladder", profile.MdLadder.Thresholds);
            CheckLadder(problems, "cusumRaw ladder", profile.CusumRawLadder.Thresholds);

            if (problems.Count > 0)
            {
                throw new InvalidDataException(
                    "The new profile wasn't written:" + Environment.NewLine + string.Join(Environment.NewLine, problems));
            }
        }

        private static void CheckLadder(List<string> problems, string name, double[] anchors)
        {
            for (int i = 0; i < anchors.Length; i++)
            {
                if (!double.IsFinite(anchors[i]))
                    problems.Add($"  {name}: anchor {i} is {anchors[i]}.");
                else if (anchors[i] < 0)
                    problems.Add($"  {name}: anchor {i} is below 0 ({anchors[i]}).");

                if (i > 0 && anchors[i] < anchors[i - 1])
                    problems.Add($"  {name}: anchor {i} ({anchors[i]}) is below anchor {i - 1} ({anchors[i - 1]}).");
            }
        }
    }
}
