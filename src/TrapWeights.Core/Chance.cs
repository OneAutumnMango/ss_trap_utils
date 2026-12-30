namespace TrapWeights.Core
{
    public static class Chance
    {
        /// <summary>A weight's share of the total, in percent. 0 when nothing can be picked.</summary>
        public static double Percent(int weight, int total) => total <= 0 ? 0.0 : weight * 100.0 / total;
    }
}
