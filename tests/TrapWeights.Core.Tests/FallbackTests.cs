using TrapWeights.Core;
using Xunit;

namespace TrapWeights.Core.Tests
{
    public class FallbackTests
    {
        [Fact] public void NoPick_WithEntry_Needed() => Assert.True(Fallback.Needed(false, 0, true));
        [Fact] public void ZeroPick_WithEntry_Needed() => Assert.True(Fallback.Needed(true, 0, true));
        [Fact] public void GoodPick_NotNeeded() => Assert.False(Fallback.Needed(true, 10, true));
        [Fact] public void NoEntry_NeverNeeded() => Assert.False(Fallback.Needed(false, 0, false));
    }
}
