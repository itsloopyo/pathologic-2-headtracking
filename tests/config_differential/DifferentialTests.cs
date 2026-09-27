using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using BepInEx.Configuration;
using Pathologic2HeadTracking.Legacy;
using Xunit;

namespace Pathologic2HeadTracking.ConfigTests.ConfigDifferential
{
    /// <summary>
    /// Comparison 1: the newest published build's reader (the oracle) against the frozen reader
    /// (the import), over every input. What differs is what players see change that the
    /// conversion did not cause. The frozen reader was taken from the same ConfigManager.cs the
    /// dev build compiled, so there is no such difference and none is allowed.
    /// </summary>
    public class DifferentialTests
    {
        // The oracle is the dev build's own reader, byte for byte; `git show dev:<path> | sha256sum`.
        private static readonly Dictionary<string, string> OracleHashes = new Dictionary<string, string>
        {
            { "tests/config_differential/Oracle/ConfigManager.cs", "0ff7f55b17ce689af48babf716d448ade052a7c339ceede4915e097462f9e65b" },
        };

        // The frozen import. A change to either file changes how players' legacy files are read.
        private static readonly Dictionary<string, string> FrozenHashes = new Dictionary<string, string>
        {
            { "src/Pathologic2HeadTracking/Legacy/LegacyConfig.cs", "fbe2b2c60a936e9862d038d20e63accc79708351b39a1f5e5fd1796e7d823b5f" },
            { "src/Pathologic2HeadTracking/Legacy/LegacyConfigReader.cs", "3c290ecdfbd4246fe3ef470bd07109da1e4ba36ed6b6a46f1c94a611ed261cef" },
        };

        [Fact]
        public void OracleIsThePublishedReader()
        {
            foreach (KeyValuePair<string, string> file in OracleHashes)
            {
                Assert.Equal(file.Value, Sha256(file.Key));
            }
        }

        [Fact]
        public void FrozenImportIsUnchanged()
        {
            foreach (KeyValuePair<string, string> file in FrozenHashes)
            {
                Assert.Equal(file.Value, Sha256(file.Key));
            }
        }

        [Fact]
        public void KeysAreEveryDefinitionTheReaderBinds()
        {
            string dir = RepoPaths.Scratch();
            ConfigFile file = BepInExHost.Open(Path.Combine(dir, BepInExHost.Guid + ".cfg"), "0.0.0");
            LegacyConfigReader.Read(file);
            var bound = file.Keys.Select(d => d.Section + "\n" + d.Key).ToList();
            var listed = LegacyConfigReader.Keys.Select(k => k.Section + "\n" + k.Key).ToList();
            Assert.Equal(bound.OrderBy(x => x, StringComparer.Ordinal), listed.OrderBy(x => x, StringComparer.Ordinal));
            Assert.Empty(Directory.GetFiles(dir));
            Directory.Delete(dir, true);
        }

        [Fact]
        public void ComparisonOne()
        {
            string dir = RepoPaths.Scratch();
            var unexpected = new List<string>();
            int inputs = 0;
            int refused = 0;
            foreach (KeyValuePair<string, byte[]> input in Corpus.Inputs())
            {
                inputs++;
                string oraclePath = Place(dir, "oracle", input.Value);
                string importPath = Place(dir, "import", input.Value);
                DateTime written = input.Value == null ? default(DateTime) : File.GetLastWriteTimeUtc(importPath);

                LegacyReading oracle = LegacyReading.Oracle(oraclePath);
                LegacyReading import = LegacyReading.Import(importPath);

                if (input.Value == null)
                {
                    Assert.False(File.Exists(importPath), input.Key + ": the frozen reader created the file");
                }
                else
                {
                    Assert.True(File.ReadAllBytes(importPath).SequenceEqual(input.Value), input.Key + ": the frozen reader changed the file");
                    Assert.Equal(written, File.GetLastWriteTimeUtc(importPath));
                }

                if (oracle.Status == LoadStatus.Refused && import.Status == LoadStatus.Refused)
                {
                    refused++;
                    continue;
                }
                List<string> differences = LegacyReading.Differences(oracle, import);
                if (differences.Count == 0) continue;
                unexpected.Add(input.Key + ": " + string.Join("; ", differences.ToArray()));
            }
            Directory.Delete(dir, true);
            Assert.True(unexpected.Count == 0, string.Join("\n", unexpected.Take(40).ToArray()));
            Assert.True(inputs > 500, "the corpus produced " + inputs + " inputs");
            Assert.True(refused < inputs / 10, refused + " of " + inputs + " inputs made BepInEx refuse the file");
        }

        /// <summary>
        /// The readings above run BepInEx's own ConfigFile, the one vendor/bepinex ships. What a
        /// published build read depends on the BepInEx the player has, which the installer takes
        /// from that zip.
        /// </summary>
        [Fact]
        public void ReadsWithTheVendoredBepInEx()
        {
            Assert.Equal(new Version(5, 4, 23, 5), typeof(ConfigFile).Assembly.GetName().Version);
        }

        internal static string Place(string dir, string name, byte[] bytes)
        {
            string folder = Path.Combine(dir, name);
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, BepInExHost.Guid + ".cfg");
            if (bytes != null) File.WriteAllBytes(path, bytes);
            return path;
        }

        internal static string Sha256(string repoPath)
        {
            byte[] bytes = File.ReadAllBytes(Path.Combine(RepoPaths.Root, repoPath.Replace('/', Path.DirectorySeparatorChar)));
            using (SHA256 sha = SHA256.Create())
            {
                var text = new StringBuilder();
                foreach (byte b in sha.ComputeHash(bytes)) text.Append(b.ToString("x2"));
                return text.ToString();
            }
        }
    }
}
