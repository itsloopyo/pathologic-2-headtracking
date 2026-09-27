using System.IO;
using BepInEx.Configuration;
using CameraUnlock.Core.Config;

namespace Pathologic2HeadTracking.Legacy
{
    /// <summary>
    /// Frozen: the Bind calls the last build before the canonical config ran on the plugin's
    /// <see cref="ConfigFile"/>, each definition's section, key, type, default, description and
    /// acceptable values unchanged. Reads
    /// BepInEx\config\com.cameraunlock.pathologic2.headtracking.cfg exactly as that build did and
    /// writes nothing. Never edit this file.
    /// </summary>
    internal static class LegacyConfigReader
    {
        public const string General = "General";
        public const string UI = "UI";
        public const string Keybindings = "Keybindings";
        public const string Network = "Network";
        public const string Sensitivity = "Sensitivity";
        public const string Smoothing = "Smoothing";
        public const string Position = "Position";
        public const string Collision = "Collision";
        public const string Aim = "Aim";
        public const string Diagnostics = "Diagnostics";

        /// <summary>Every section and key <see cref="Read"/> binds, in the order it binds them.</summary>
        public static readonly LegacyKey[] Keys =
        {
            new LegacyKey(General, "EnabledOnStartup"),
            new LegacyKey(General, "ShowStartupNotification"),
            new LegacyKey(General, "WorldSpaceYaw"),
            new LegacyKey(UI, "ShowConnectionNotifications"),
            new LegacyKey(UI, "ShowReticle"),
            new LegacyKey(Keybindings, "ToggleKey"),
            new LegacyKey(Keybindings, "CycleTrackingModeKey"),
            new LegacyKey(Keybindings, "YawModeKey"),
            new LegacyKey(Keybindings, "ToggleReticleKey"),
            new LegacyKey(Network, "UDPPort"),
            new LegacyKey(Sensitivity, "YawSensitivity"),
            new LegacyKey(Sensitivity, "PitchSensitivity"),
            new LegacyKey(Sensitivity, "RollSensitivity"),
            new LegacyKey(Smoothing, "LocalSmoothing"),
            new LegacyKey(Smoothing, "RemoteSmoothing"),
            new LegacyKey(Position, "PositionEnabled"),
            new LegacyKey(Position, "PositionSensitivityX"),
            new LegacyKey(Position, "PositionSensitivityY"),
            new LegacyKey(Position, "PositionSensitivityZ"),
            new LegacyKey(Position, "PositionLimitX"),
            new LegacyKey(Position, "PositionLimitY"),
            new LegacyKey(Position, "PositionLimitZ"),
            new LegacyKey(Position, "PositionLimitZBack"),
            new LegacyKey(Position, "TrackerPivotForward"),
            new LegacyKey(Collision, "CollisionEnabled"),
            new LegacyKey(Collision, "CollisionMargin"),
            new LegacyKey(Collision, "CollisionReleaseSmoothing"),
            new LegacyKey(Collision, "CollisionLayers"),
            new LegacyKey(Aim, "AimLayers"),
            new LegacyKey(Aim, "AimNpcHitLayers"),
            new LegacyKey(Diagnostics, "LogFrameTiming"),
            new LegacyKey(Diagnostics, "LogAimGeometry"),
            new LegacyKey(Diagnostics, "LogSceneSurvey"),
        };

        /// <summary>
        /// Reads the settings the way the published build did, through BepInEx's own parser and
        /// clamping. BepInEx read the .cfg once already, in the ConfigFile constructor, so this
        /// turns saving off, reads the file again and then binds. Returns the defaults when the
        /// file is absent, as that build ran on a first start.
        /// </summary>
        public static LegacyConfig Read(ConfigFile config)
        {
            config.SaveOnConfigSet = false;
            if (File.Exists(config.ConfigFilePath))
            {
                config.Reload();
            }

            var c = new LegacyConfig();

            c.EnabledOnStartup = config.Bind(
                General, "EnabledOnStartup", c.EnabledOnStartup,
                "Whether head tracking is enabled when the game starts").Value;

            c.ShowStartupNotification = config.Bind(
                General, "ShowStartupNotification", c.ShowStartupNotification,
                "Whether to show a notification when the plugin initializes").Value;

            c.WorldSpaceYaw = config.Bind(
                General, "WorldSpaceYaw", c.WorldSpaceYaw,
                "Yaw mode: true = horizon-locked yaw (default), false = camera-local").Value;

            c.ShowConnectionNotifications = config.Bind(
                UI, "ShowConnectionNotifications", c.ShowConnectionNotifications,
                "Whether to show notifications when the OpenTrack connection is lost or restored").Value;

            c.ShowReticle = config.Bind(
                UI, "ShowReticle", c.ShowReticle,
                "Show a dot where the line of the shot stops. Pathologic 2 draws no "
                + "crosshair of its own, and its interaction prompt only appears when "
                + "something in front of you can be used, so with the view decoupled "
                + "from aim there is otherwise nothing marking where a revolver, rifle "
                + "or shotgun is pointed. The dot stands down whenever the game's own "
                + "prompt is on screen, which the mod moves to the same point, so there "
                + "are never two markers at once.").Value;

            c.ToggleKey = config.Bind(
                Keybindings, "ToggleKey", c.ToggleKey,
                "Key to toggle head tracking on/off").Value;

            c.CycleTrackingModeKey = config.Bind(
                Keybindings, "CycleTrackingModeKey", c.CycleTrackingModeKey,
                "Key to cycle tracking mode (full -> rotation only -> position only -> full)").Value;

            c.YawModeKey = config.Bind(
                Keybindings, "YawModeKey", c.YawModeKey,
                "Key to toggle world-locked vs camera-local yaw").Value;

            c.ToggleReticleKey = config.Bind(
                Keybindings, "ToggleReticleKey", c.ToggleReticleKey,
                "Key to toggle the aim dot on/off").Value;

            c.UDPPort = config.Bind(
                Network, "UDPPort", c.UDPPort,
                new ConfigDescription(
                    "UDP port to listen for OpenTrack data",
                    new AcceptableValueRange<int>(1024, 65535))).Value;

            c.YawSensitivity = config.Bind(
                Sensitivity, "YawSensitivity", c.YawSensitivity,
                new ConfigDescription(
                    "Multiplier for horizontal head rotation (left/right)",
                    new AcceptableValueRange<float>(0.1f, 3.0f))).Value;

            c.PitchSensitivity = config.Bind(
                Sensitivity, "PitchSensitivity", c.PitchSensitivity,
                new ConfigDescription(
                    "Multiplier for vertical head rotation (up/down)",
                    new AcceptableValueRange<float>(0.1f, 3.0f))).Value;

            c.RollSensitivity = config.Bind(
                Sensitivity, "RollSensitivity", c.RollSensitivity,
                new ConfigDescription(
                    "Multiplier for head tilt (ear to shoulder)",
                    new AcceptableValueRange<float>(0.1f, 3.0f))).Value;

            c.LocalSmoothing = config.Bind(
                Smoothing, "LocalSmoothing", c.LocalSmoothing,
                new ConfigDescription(
                    "Smoothing applied when the tracker runs on this machine (loopback). 0 = none, 1 = heavy.",
                    new AcceptableValueRange<float>(0f, 1f))).Value;

            c.RemoteSmoothing = config.Bind(
                Smoothing, "RemoteSmoothing", c.RemoteSmoothing,
                new ConfigDescription(
                    "Smoothing applied when the tracker is a remote device on the network. 0 = none, 1 = heavy.",
                    new AcceptableValueRange<float>(0f, 1f))).Value;

            c.PositionEnabled = config.Bind(
                Position, "PositionEnabled", c.PositionEnabled,
                "Enable positional tracking (lean in/out/side-to-side)").Value;

            c.PositionSensitivityX = config.Bind(
                Position, "PositionSensitivityX", c.PositionSensitivityX,
                new ConfigDescription(
                    "Multiplier for lateral (left/right) position",
                    new AcceptableValueRange<float>(0f, 5.0f))).Value;

            c.PositionSensitivityY = config.Bind(
                Position, "PositionSensitivityY", c.PositionSensitivityY,
                new ConfigDescription(
                    "Multiplier for vertical (up/down) position",
                    new AcceptableValueRange<float>(0f, 5.0f))).Value;

            c.PositionSensitivityZ = config.Bind(
                Position, "PositionSensitivityZ", c.PositionSensitivityZ,
                new ConfigDescription(
                    "Multiplier for depth (forward/back) position",
                    new AcceptableValueRange<float>(0f, 5.0f))).Value;

            c.PositionLimitX = config.Bind(
                Position, "PositionLimitX", c.PositionLimitX,
                new ConfigDescription(
                    "Maximum lateral displacement in meters",
                    new AcceptableValueRange<float>(0.01f, 0.5f))).Value;

            c.PositionLimitY = config.Bind(
                Position, "PositionLimitY", c.PositionLimitY,
                new ConfigDescription(
                    "Maximum vertical displacement in meters",
                    new AcceptableValueRange<float>(0.01f, 0.5f))).Value;

            c.PositionLimitZ = config.Bind(
                Position, "PositionLimitZ", c.PositionLimitZ,
                new ConfigDescription(
                    "Maximum forward displacement in meters",
                    new AcceptableValueRange<float>(0.01f, 0.5f))).Value;

            c.PositionLimitZBack = config.Bind(
                Position, "PositionLimitZBack", c.PositionLimitZBack,
                new ConfigDescription(
                    "Maximum backward displacement in meters",
                    new AcceptableValueRange<float>(0.01f, 0.5f))).Value;

            c.TrackerPivotForward = config.Bind(
                Position, "TrackerPivotForward", c.TrackerPivotForward,
                new ConfigDescription(
                    "Distance from the neck pivot to the tracked face point, in meters. "
                    + "Compensates the lateral arc head yaw puts into the position data. "
                    + "Leave at 0 unless your tracker sends a neck-pivoted position it "
                    + "does not already correct.",
                    new AcceptableValueRange<float>(0f, 0.20f))).Value;

            c.CollisionEnabled = config.Bind(
                Collision, "CollisionEnabled", c.CollisionEnabled,
                "Cut a lean back to whatever the level leaves room for, so the view "
                + "never ends up inside a wall. No effect in rotation-only mode. Off "
                + "until the sweep has been seen engaging on a real wall in this game.").Value;

            c.CollisionMargin = config.Bind(
                Collision, "CollisionMargin", c.CollisionMargin,
                new ConfigDescription(
                    "Distance in meters the eye is held off a surface. Raised at runtime "
                    + "if it does not clear the camera's near clip plane, since anything "
                    + "closer than that is culled and the player sees through the wall "
                    + "anyway.",
                    new AcceptableValueRange<float>(0.02f, 0.6f))).Value;

            c.CollisionReleaseSmoothing = config.Bind(
                Collision, "CollisionReleaseSmoothing", c.CollisionReleaseSmoothing,
                new ConfigDescription(
                    "Smoothing applied as the lean opens back up after an obstruction "
                    + "clears. 0.9 is a 200ms time constant. Tightening is never smoothed.",
                    new AcceptableValueRange<float>(0f, 1f))).Value;

            c.CollisionLayers = config.Bind(
                Collision, "CollisionLayers", c.CollisionLayers,
                "Physics layers the lean sweep treats as solid, by name. Names this "
                + "build of the game does not define are reported in the log and skipped, "
                + "and the whole layer table this build declares is logged next to them. "
                + "InvisibleWall is on the list because it stops the player, so leaning "
                + "through it would put the eye somewhere the level was never dressed for.").Value;

            c.AimLayers = config.Bind(
                Aim, "AimLayers", c.AimLayers,
                "Physics layers a shot is treated as stopping on, by name. This sets the "
                + "depth the reticle is drawn at, so it is an allow-list rather than a "
                + "blacklist - the world is full of trigger volumes a ray would otherwise "
                + "stop on, collapsing the depth onto whatever the player is standing in. "
                + "Player, Triggers, Regions, TriggerInteract, Fog Portals and Reflection "
                + "Probe are the layers deliberately left off. The mod logs every layer "
                + "this build declares, and what each one answers for the current aim, "
                + "when Diagnostics/LogAimGeometry is on.").Value;

            c.AimNpcHitLayers = config.Bind(
                Aim, "AimNpcHitLayers", c.AimNpcHitLayers,
                "Layers whose TRIGGER colliders also stop a shot. Pathologic 2 hangs its "
                + "NPC hit boxes on triggers, and RaycastAbilityProjectile keeps exactly "
                + "the trigger hits on this layer while discarding every other one. "
                + "Without it the reticle marks the wall behind a man rather than the man.").Value;

            c.LogFrameTiming = config.Bind(
                Diagnostics, "LogFrameTiming", c.LogFrameTiming,
                "Log peak frame gaps, mod callback durations and garbage collections every ten seconds.").Value;

            c.LogAimGeometry = config.Bind(
                Diagnostics, "LogAimGeometry", c.LogAimGeometry,
                "Log one line per second carrying the applied pose, lean, aim distance "
                + "and reticle offset together, so a projection fault can be settled by "
                + "arithmetic rather than by playing.").Value;

            c.LogSceneSurvey = config.Bind(
                Diagnostics, "LogSceneSurvey", c.LogSceneSurvey,
                "Log the camera set, the physics layer table and the HUD element the "
                + "reticle is moved through, once per world load.").Value;

            return c;
        }
    }
}
