using BaselineBuilderNew.Config.Settings;

namespace BaselineBuilderNew.Noise
{
    internal sealed class GridDefinition
    {
        private const double StepTolerance = 1e-9;


        public int Count { get; }

        public IReadOnlyList<double> Exponents { get; }

        public IReadOnlyList<double> Ratios { get; }


        public GridDefinition(GridSettings settings)
        {
            double min = settings.MinExponent;
            double max = settings.MaxExponent;
            double step = settings.Step;

            if (!double.IsFinite(min) || !double.IsFinite(max) || !double.IsFinite(step) || step <= 0.0 || max <= min)
            {
                throw new ArgumentException(
                    $"Invalid grid: MinExponent = {min}, MaxExponent = {max}, Step = {step}. " +
                    "Step must be above 0 and MaxExponent above MinExponent.", nameof(settings));
            }

            double steps = (max - min) / step;
            int wholeSteps = (int)Math.Round(steps);

            if (Math.Abs(steps - wholeSteps) > StepTolerance)
            {
                throw new ArgumentException(
                    $"Invalid grid: {max} - {min} isn't a whole number of steps of {step}.", nameof(settings));
            }

            Count = wholeSteps + 1;

            double[] exponents = new double[Count];
            double[] ratios = new double[Count];

            for (int g = 0; g < Count; g++)
            {
                exponents[g] = min + g * step;
                ratios[g] = Math.Pow(10.0, exponents[g]);
            }

            Exponents = exponents;
            Ratios = ratios;
        }
    }
}
