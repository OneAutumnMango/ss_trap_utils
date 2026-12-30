namespace TrapWeights.Core
{
    public static class Fallback
    {
        /// <summary>
        /// Whether to draw again with the game's weights: the draw gave nothing (or a weight-0 trap) from a pool
        /// that has an override, so the override may be what emptied it.
        /// </summary>
        public static bool Needed(bool hasPick, int pickWeight, bool poolHasEntry) => poolHasEntry && (!hasPick || pickWeight == 0);
    }
}
