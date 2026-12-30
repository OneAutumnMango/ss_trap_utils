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

        [Fact]
        public void Increase_FromVanilla()
        {
            var s = new WeightStore();
            s.Increase("a", 37);
            Assert.Equal(47, s.Effective("a", 37));
            Assert.True(s.IsOverridden("a", 37));
        }

        [Fact]
        public void Unique_UpDownDown()
        {
            var s = new WeightStore();
            s.Increase("a", 2);
            Assert.Equal(12, s.Effective("a", 2));
            s.Decrease("a", 2);
            Assert.Equal(2, s.Effective("a", 2));
            Assert.False(s.IsOverridden("a", 2));
            s.Decrease("a", 2);
            Assert.Equal(0, s.Effective("a", 2));
        }

        [Fact]
        public void FromZero_LowVanilla()
        {
            var s = Load("a=0");
            s.Increase("a", 2);
            Assert.Equal(2, s.Effective("a", 2));
        }

        [Fact]
        public void FromZero_HighVanilla()
        {
            var s = Load("a=0");
            s.Increase("a", 37);
            Assert.Equal(10, s.Effective("a", 37));
        }

        [Fact]
        public void Decrease_PassingVanilla()
        {
            var s = Load("a=40");
            s.Decrease("a", 37);
            Assert.Equal(37, s.Effective("a", 37));
            s.Decrease("a", 37);
            Assert.Equal(27, s.Effective("a", 37));
        }

        [Fact]
        public void Clamps()
        {
            var high = Load("a=9995");
            high.Increase("a", 37);
            Assert.Equal(9999, high.Effective("a", 37));

            var low = Load("a=0");
            low.Decrease("a", 37);
            Assert.Equal(0, low.Effective("a", 37));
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
