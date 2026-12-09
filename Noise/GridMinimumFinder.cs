namespace BaselineBuilderNew.Noise
{
    /// <param name="Index">The grid point with the lowest cost.</param>
    /// <param name="IsAtSearchLimit">
    /// The lowest point is the first or last one, so the true minimum may be outside the grid.
    /// </param>
    internal readonly record struct GridMinimum(int Index, bool IsAtSearchLimit);

    /// <summary>Finds the grid point with the lowest cost. The best grid point is used as it is, with no refinement.</summary>
    internal sealed class GridMinimumFinder
    {
        public GridMinimum Find(IReadOnlyList<double> costs)
        {
            if (costs.Count == 0)
            {
                throw new ArgumentException("There are no costs to search.", nameof(costs));
            }

            int best = 0;

            for (int gridIndex = 0; gridIndex < costs.Count; gridIndex++)
            {
                if (!double.IsFinite(costs[gridIndex]))
                {
                    throw new ArgumentException($"The cost at grid point {gridIndex} isn't a finite number ({costs[gridIndex]}).", nameof(costs));
                }

                // Strictly lower: on a tie, the first (smallest ρ) wins
                if (costs[gridIndex] < costs[best])
                {
                    best = gridIndex;
                }
            }

            return new GridMinimum(best, best == 0 || best == costs.Count - 1);
        }
    }
}
