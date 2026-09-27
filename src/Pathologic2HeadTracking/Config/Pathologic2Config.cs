using CameraUnlock.Core.Config;

namespace Pathologic2HeadTracking.Config
{
    /// <summary>
    /// Everything the mod reads from BepInEx\config\CameraUnlock.ini. Unity-free, so the config
    /// test project compiles it and holds the committed file to it.
    /// </summary>
    public sealed class Pathologic2Config : HeadTrackingConfigData
    {
        /// <summary>The game's name as data/games.json spells it.</summary>
        public const string DisplayName = "Pathologic 2";

        public Pathologic2Config()
        {
            CollisionMargin = 0.15f;
        }

        public bool ShowStartupNotification { get; set; } = true;

        public bool ShowConnectionNotifications { get; set; } = true;

        public string[] CollisionLayers { get; set; } =
        {
            "Default", "Doors", "Buildings", "Indoor", "Indoor Isolated", "Key Building", "Terrain", "InvisibleWall",
        };

        public string[] AimLayers { get; set; } =
        {
            "Default", "Doors", "Buildings", "Indoor_Transparant_Object", "Dynamic", "Target", "Indoor",
            "Indoor Isolated", "Dynamic_Sunless", "Ragdoll", "Key Building", "Unimportant Object", "Pond", "Terrain",
        };

        public string[] AimNpcHitLayers { get; set; } = { "Npc Hit Colliders" };

        public bool LogFrameTiming { get; set; }

        public bool LogAimGeometry { get; set; }

        public bool LogSceneSurvey { get; set; }

        public static ConfigTable<Pathologic2Config> Table()
        {
            return HeadTrackingConfigTable.Create<Pathologic2Config>(
                    ConfigConcepts.UdpPort,
                    ConfigConcepts.EnableOnStartup,
                    ConfigConcepts.WorldSpaceYaw,
                    ConfigConcepts.RotationEnabled,
                    ConfigConcepts.LocalSmoothing,
                    ConfigConcepts.RemoteSmoothing,
                    ConfigConcepts.PositionEnabled,
                    ConfigConcepts.PositionLimitX,
                    ConfigConcepts.PositionLimitY,
                    ConfigConcepts.PositionLimitYDown,
                    ConfigConcepts.PositionLimitZ,
                    ConfigConcepts.PositionLimitZBack,
                    ConfigConcepts.CollisionEnabled,
                    ConfigConcepts.CollisionMargin,
                    ConfigConcepts.CollisionReleaseSmoothing,
                    ConfigConcepts.ToggleKey,
                    ConfigConcepts.CycleTrackingModeKey,
                    ConfigConcepts.YawModeKey)
                .Select(ConfigConcepts.WorldSpaceYaw).Writable()
                .Select(ConfigConcepts.RotationEnabled).Writable()
                .Select(ConfigConcepts.PositionEnabled).Writable()
                .Select(ConfigConcepts.CollisionMargin)
                .Comment("How far, in metres, the view is held off a wall when you lean into it.\n" +
                         "The mod raises it to clear the camera's near clip distance if it does not.")
                .Local("Position", "CollisionLayers", c => c.CollisionLayers, (c, v) => c.CollisionLayers = v,
                    new StringListCodec(),
                    "Physics layers, by name, that stop a lean. A name this build of the game\n" +
                    "does not define is skipped and named in the log.")
                .Engine()
                .Local("Notifications", "ShowStartupNotification", c => c.ShowStartupNotification,
                    (c, v) => c.ShowStartupNotification = v, new BoolCodec(),
                    "true: show whether head tracking is on, and its hotkeys, when the game starts.")
                .Local("Notifications", "ShowConnectionNotifications", c => c.ShowConnectionNotifications,
                    (c, v) => c.ShowConnectionNotifications = v, new BoolCodec(),
                    "true: show a message when tracker data starts or stops arriving.")
                .Local("Aim", "AimLayers", c => c.AimLayers, (c, v) => c.AimLayers = v, new StringListCodec(),
                    "Physics layers, by name, that a shot stops on. The aim dot and the game's\n" +
                    "interaction prompt are drawn on the first of them along your aim. A name this\n" +
                    "build of the game does not define is skipped and named in the log.")
                .Engine()
                .Local("Aim", "AimNpcHitLayers", c => c.AimNpcHitLayers, (c, v) => c.AimNpcHitLayers = v,
                    new StringListCodec(),
                    "Layers whose trigger colliders also stop a shot: the game hangs its NPC hit\n" +
                    "boxes on triggers.")
                .Engine()
                .Local("Diagnostics", "LogFrameTiming", c => c.LogFrameTiming, (c, v) => c.LogFrameTiming = v,
                    new BoolCodec(),
                    "true: log peak frame gaps, the mod's own time per frame and garbage collections\n" +
                    "every ten seconds.")
                .Local("Diagnostics", "LogAimGeometry", c => c.LogAimGeometry, (c, v) => c.LogAimGeometry = v,
                    new BoolCodec(),
                    "true: log the applied pose, lean, aim distance and aim dot position once a second.")
                .Local("Diagnostics", "LogSceneSurvey", c => c.LogSceneSurvey, (c, v) => c.LogSceneSurvey = v,
                    new BoolCodec(),
                    "true: log the cameras, the physics layer table and the HUD element the prompt\n" +
                    "is moved through, once per world load.");
        }
    }
}
