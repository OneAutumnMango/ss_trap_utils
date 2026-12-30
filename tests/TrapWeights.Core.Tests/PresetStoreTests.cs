using System;
using System.IO;
using Xunit;

namespace TrapWeights.Core.Tests
{
    public sealed class PresetStoreTests : IDisposable
    {
        private const string Id = "69861564-38db-4ea8-a940-ceb67ddc9502";
        private const string Other = "7dfb7643-53e3-488e-a42f-b44955edb59d";

        private readonly string _root = Path.Combine(Path.GetTempPath(), "TrapWeightsTests-" + Guid.NewGuid());
        private string Folder => Path.Combine(_root, "store");
        private PresetStore Store => new PresetStore(Folder);

        public void Dispose()
        {
            if (Directory.Exists(_root)) Directory.Delete(_root, true);
        }

        private static WeightStore Weights(string text) => WeightStore.Parse(text, out _);

        private string Load(string id) => Store.Load(id, out _).Serialize();

        [Fact]
        public void Weights_KeptPerPreset()
        {
            Store.Save(Id, Weights("a=1;b=2"));
            Store.Save(Other, Weights("a=3"));
            Assert.Equal("a=1;b=2", Load(Id));
            Assert.Equal("a=3", Load(Other));
        }

        [Fact]
        public void Save_Replaces()
        {
            Store.Save(Id, Weights("a=1;b=2"));
            Store.Save(Id, new WeightStore());
            Assert.Equal("", Load(Id));
        }

        [Fact]
        public void Save_SwapsInAFinishedFile()
        {
            Store.Save(Id, Weights("a=1"));
            var file = Assert.Single(Directory.GetFiles(Folder));
            // Writing into the old file would show through this handle.
            using var old = new StreamReader(new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete));
            Store.Save(Id, Weights("b=2"));
            Assert.Equal("a=1", old.ReadToEnd());
            Assert.Equal("b=2", Load(Id));
            Assert.Equal(file, Assert.Single(Directory.GetFiles(Folder)));
        }

        [Fact]
        public void Save_Fails_KeepsOldAndNoTempFile()
        {
            Store.Save(Id, Weights("a=1"));
            var file = Assert.Single(Directory.GetFiles(Folder));
            using (new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.None))
                Assert.ThrowsAny<Exception>(() => Store.Save(Id, Weights("b=2")));
            Assert.Equal("a=1", Load(Id));
            Assert.Equal(file, Assert.Single(Directory.GetFiles(Folder)));
        }

        [Fact]
        public void Load_Unreadable_Throws()
        {
            // The caller must be able to tell this from a preset without weights.
            Store.Save(Id, Weights("a=1"));
            using (new FileStream(Assert.Single(Directory.GetFiles(Folder)), FileMode.Open, FileAccess.Read, FileShare.None))
                Assert.ThrowsAny<IOException>(() => Load(Id));
        }

        [Fact]
        public void Load_Unknown_IsEmpty()
        {
            Assert.Equal("", Store.Load(Id, out var skipped).Serialize());
            Assert.Empty(skipped);
        }

        [Fact]
        public void Load_BadFile_KeepsGoodEntries()
        {
            Store.Save(Id, Weights("a=1"));
            var file = Assert.Single(Directory.GetFiles(Folder));
            File.WriteAllText(file, "{junk\0;b=-1;c=5\r\n");
            Assert.Equal("c=5", Store.Load(Id, out var skipped).Serialize());
            Assert.Equal(2, skipped.Count);
        }

        [Fact]
        public void Ids_IgnoreCaseAndSpaces()
        {
            // The game treats preset ids the same way in its file names.
            Store.Save(Id, Weights("a=1"));
            Store.SetDefault(Id);
            Assert.Equal("a=1", Load(" " + Id.ToUpperInvariant() + " "));
            Assert.True(Store.IsDefault(" " + Id.ToUpperInvariant()));
        }

        [Fact]
        public void Default_AtMostOne()
        {
            Assert.Null(Store.DefaultId);
            Assert.False(Store.IsDefault(null));
            Store.SetDefault(Id);
            Store.SetDefault(Other);
            Assert.False(Store.IsDefault(Id));
            Assert.True(Store.IsDefault(Other));
            Store.ClearDefault();
            Assert.Null(Store.DefaultId);
            Store.ClearDefault();
        }

        [Fact]
        public void Default_BlankFile_IsNone()
        {
            Store.SetDefault(Id);
            File.WriteAllText(Assert.Single(Directory.GetFiles(Folder)), " \r\n");
            Assert.Null(Store.DefaultId);
        }

        [Fact]
        public void Delete_RemovesWeightsAndDefault()
        {
            Store.Save(Id, Weights("a=1"));
            Store.SetDefault(Id);
            Store.Delete(Id);
            Assert.Equal("", Load(Id));
            Assert.Null(Store.DefaultId);
            Store.Delete(Id);
        }

        [Fact]
        public void Delete_KeepsOthers()
        {
            Store.Save(Other, Weights("a=1"));
            Store.SetDefault(Other);
            Store.Delete(Id);
            Assert.Equal("a=1", Load(Other));
            Assert.True(Store.IsDefault(Other));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(" ")]
        [InlineData("..")]
        [InlineData("../victim")]
        [InlineData("..\\victim")]
        [InlineData("C:victim")]
        [InlineData("a/b")]
        [InlineData("a\nb")]
        public void UnsafeIds_NeverTouchFiles(string id)
        {
            Directory.CreateDirectory(_root);
            var victim = Path.Combine(_root, "victim.txt");
            File.WriteAllText(victim, "a=1");

            Assert.Throws<ArgumentException>(() => Store.Save(id, Weights("a=2")));
            Assert.Throws<ArgumentException>(() => Store.SetDefault(id));
            Assert.Equal("", Load(id));
            Store.Delete(id);

            Assert.Equal("a=1", File.ReadAllText(victim));
            Assert.False(Directory.Exists(Folder));
        }

        [Theory]
        [InlineData("default")]
        [InlineData("con")]
        public void SpecialNames_AreOrdinaryIds(string id)
        {
            Store.SetDefault(Id);
            Store.Save(id, Weights("a=1"));
            Assert.Equal("a=1", Load(id));
            Assert.True(Store.IsDefault(Id));
        }
    }
}
