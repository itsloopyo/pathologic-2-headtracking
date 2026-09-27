using System;
using System.IO;
using BepInEx.Configuration;
using CameraUnlock.Core.Config;

namespace Pathologic2HeadTracking.Config
{
    internal static class Pathologic2ConfigOwner
    {
        public const string FileName = "CameraUnlock.ini";

        /// <summary>
        /// The owner of BepInEx\config\CameraUnlock.ini: the plugin's own .cfg beside it is the
        /// legacy file, imported through the plugin's ConfigFile while CameraUnlock.ini is absent.
        /// The mod passes <see cref="DefaultsFile.PerUser"/>, a test a scratch file.
        /// </summary>
        public static ConfigOwnerOptions<Pathologic2Config> Options(ConfigFile pluginConfig, DefaultsFile defaults, Action<string> statusSink)
        {
            string legacyPath = pluginConfig.ConfigFilePath;
            return new ConfigOwnerOptions<Pathologic2Config>
            {
                Path = Path.Combine(Path.GetDirectoryName(legacyPath), FileName),
                Table = Pathologic2Config.Table(),
                Header = new RenderHeader(Pathologic2Config.DisplayName),
                Import = LegacyMigration.Import(pluginConfig),
                LegacySourcePath = legacyPath,
                Defaults = defaults,
                StatusSink = statusSink,
            };
        }
    }
}
