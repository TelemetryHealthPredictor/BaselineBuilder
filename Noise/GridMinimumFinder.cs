namespace BaselineBuilderNew.Noise
{
    internal readonly record struct GridMinimum(int Index, bool IsAtSearchLimit);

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

                if (costs[gridIndex] < costs[best])
                {
                    best = gridIndex;
                }
            }

            return new GridMinimum(best, best == 0 || best == costs.Count - 1);
        }
    }
}
