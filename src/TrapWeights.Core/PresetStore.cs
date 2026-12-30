using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace TrapWeights.Core
{
    /// <summary>The weights saved with each of the game's rule presets, and which preset is the default. One small text file each.</summary>
    public sealed class PresetStore
    {
        private const int MaxIdLength = 100;

        private readonly string _folder;

        public PresetStore(string folder) => _folder = folder;

        private string DefaultFile => Path.Combine(_folder, "default.txt");

        /// <summary>The id of the default preset, or null.</summary>
        public string DefaultId
        {
            get
            {
                if (!File.Exists(DefaultFile)) return null;
                var id = Normalize(File.ReadAllText(DefaultFile));
                return IsSafe(id) ? id : null;
            }
        }

        public bool IsDefault(string id) => DefaultId is string current && current == Normalize(id);

        public void SetDefault(string id) => Write(DefaultFile, Checked(id));

        public void ClearDefault()
        {
            if (File.Exists(DefaultFile)) File.Delete(DefaultFile);
        }

        public void Save(string id, WeightStore weights) => Write(WeightsFile(Checked(id)), weights.Serialize());

        /// <summary>The preset's weights; empty (the game's weights) if none were saved. Bad entries are returned in <paramref name="skipped"/>.</summary>
        public WeightStore Load(string id, out List<string> skipped)
        {
            id = Normalize(id);
            var hasFile = IsSafe(id) && File.Exists(WeightsFile(id));
            return WeightStore.Parse(hasFile ? File.ReadAllText(WeightsFile(id)) : "", out skipped);
        }

        /// <summary>Forgets the preset's weights, and that it is the default.</summary>
        public void Delete(string id)
        {
            id = Normalize(id);
            if (!IsSafe(id)) return;
            if (IsDefault(id)) ClearDefault();
            if (File.Exists(WeightsFile(id))) File.Delete(WeightsFile(id));
        }

        // The prefix keeps ids apart from default.txt and from names Windows reserves, such as "con".
        private string WeightsFile(string id) => Path.Combine(_folder, "weights-" + id + ".txt");

        /// <summary>Swaps in a finished file, so that a failed write keeps the old one.</summary>
        private void Write(string file, string text)
        {
            Directory.CreateDirectory(_folder);
            var temp = file + ".tmp";
            try
            {
                File.WriteAllText(temp, text);
                if (File.Exists(file)) File.Replace(temp, file, null);
                else File.Move(temp, file);
            }
            catch
            {
                File.Delete(temp);
                throw;
            }
        }

        /// <summary>The game ignores case and outer spaces too when it names a preset's file.</summary>
        private static string Normalize(string id) => (id ?? "").Trim().ToLowerInvariant();

        private static string Checked(string id)
        {
            id = Normalize(id);
            return IsSafe(id) ? id : throw new ArgumentException($"Unusable preset id '{id}'");
        }

        /// <summary>Ids come from preset files, which players share, and end up in file names. The game's own are GUIDs.</summary>
        private static bool IsSafe(string id) =>
            id.Length > 0 && id.Length <= MaxIdLength && id.All(c => c >= 'a' && c <= 'z' || c >= '0' && c <= '9' || c == '-' || c == '_');
    }
}
