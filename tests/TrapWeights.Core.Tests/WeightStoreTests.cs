using System.Collections.Generic;
using Xunit;

namespace TrapWeights.Core.Tests
{
    public class WeightStoreTests
    {
        private static WeightStore Load(string text) => WeightStore.Parse(text, out _);

        [Fact]
        public void Untouched_UsesVanilla()
        {
            var s = new WeightStore();
            Assert.Equal(37, s.Effective("a", 37));
            Assert.False(s.IsOverridden("a", 37));
            Assert.Equal("", s.Serialize());
        }

        [Theory]
        // The last and first weight of each band.
        [InlineData(0, 1)]
        [InlineData(19, 20)]
        [InlineData(20, 25)]
        [InlineData(45, 50)]
        [InlineData(50, 60)]
        [InlineData(190, 200)]
        [InlineData(200, 250)]
        [InlineData(950, 1000)]
        [InlineData(1000, 1100)]
        public void Steps_GrowWithWeight_AndUndoEachOther(int low, int high)
        {
            const int vanilla = 5000;
            var s = Load("a=" + low);
            s.Increase("a", vanilla);
            Assert.Equal(high, s.Effective("a", vanilla));
            s.Decrease("a", vanilla);
            Assert.Equal(low, s.Effective("a", vanilla));
        }

        [Theory]
        [InlineData(35, 37)]
        [InlineData(40, 37)]
        public void Step_PassingVanilla_StopsOnIt(int from, int vanilla)
        {
            var s = Load("a=" + from);
            if (from < vanilla) s.Increase("a", vanilla);
            else s.Decrease("a", vanilla);
            Assert.Equal(vanilla, s.Effective("a", vanilla));
            Assert.False(s.HasEntry("a"));
        }

        [Fact]
        public void Step_AwayFromVanilla_IsFull()
        {
            var s = new WeightStore();
            s.Increase("a", 37);
            Assert.Equal(42, s.Effective("a", 37));
            Assert.True(s.IsOverridden("a", 37));
            s.Reset("a");
            s.Decrease("a", 37);
            Assert.Equal(32, s.Effective("a", 37));
        }

        [Fact]
        public void Steps_Clamp()
        {
            var high = Load("a=9950");
            high.Increase("a", 37);
            Assert.Equal(9999, high.Effective("a", 37));

            var low = Load("a=0");
            low.Decrease("a", 37);
            Assert.Equal(0, low.Effective("a", 37));
        }

        [Theory]
        [InlineData(500, 500)]
        [InlineData(-1, 0)]
        [InlineData(10000, 9999)]
        public void Set_StoresClamped(int typed, int expected)
        {
            var s = new WeightStore();
            s.Set("a", typed, 37);
            Assert.Equal(expected, s.Effective("a", 37));
        }

        [Fact]
        public void Set_Vanilla_NotStored()
        {
            var s = Load("a=5");
            s.Set("a", 37, 37);
            Assert.False(s.HasEntry("a"));
        }

        [Fact]
        public void BackToVanilla_NotStored()
        {
            var s = new WeightStore();
            s.Increase("a", 110);
            s.Decrease("a", 110);
            Assert.False(s.HasEntry("a"));
        }

        [Fact]
        public void Reset_OneAndAll()
        {
            var s = Load("a=1;b=2");
            s.Reset("a");
            Assert.False(s.HasEntry("a"));
            Assert.True(s.HasEntry("b"));
            s.ResetAll();
            Assert.Equal("", s.Serialize());
        }

        [Fact]
        public void Ids_IgnoreCase()
        {
            Assert.Equal(5, Load("A=5").Effective("a", 37));
        }

        [Fact]
        public void RoundTrip()
        {
            Assert.Equal("a=0;b=5", Load("b=5;a=0").Serialize());
        }

        [Fact]
        public void Parse_SkipsBadEntries()
        {
            var s = WeightStore.Parse(" a = 20 ;junk;b=-1;c=10000;d=x;=5;a=30;;", out List<string> skipped);
            Assert.Equal("a=30", s.Serialize());
            Assert.Equal(new[] { "junk", "b=-1", "c=10000", "d=x", "=5" }, skipped);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void Parse_NullOrEmpty(string text)
        {
            var s = WeightStore.Parse(text, out var skipped);
            Assert.Equal("", s.Serialize());
            Assert.Empty(skipped);
        }

        [Fact]
        public void Percent()
        {
            Assert.Equal(25.0, Chance.Percent(25, 100));
            Assert.Equal(0.0, Chance.Percent(0, 0));
        }
    }
}
