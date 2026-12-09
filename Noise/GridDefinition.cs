using BaselineBuilderNew.Config.Settings;

namespace BaselineBuilderNew.Noise
{
    /// <summary>
    /// The fixed Qc / R ratios (ρ) every flight is graded at. Because the points never move,
    /// a flight's sums at a point can be saved and added to later flights' sums.
    /// </summary>
    internal sealed class GridDefinition
    {
        // How far (MaxExponent - MinExponent) may be from a whole number of steps, to allow for rounding
        private const double StepTolerance = 1e-9;


        /// <summary>Number of grid points.</summary>
        public int Count { get; }

        /// <summary>log10(Qc / R) at each grid point, in increasing order.</summary>
        public IReadOnlyList<double> Exponents { get; }

        /// <summary>Qc / R at each grid point, in increasing order.</summary>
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

            // Each point is computed from the start, not by adding Step repeatedly, so rounding doesn't build up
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
