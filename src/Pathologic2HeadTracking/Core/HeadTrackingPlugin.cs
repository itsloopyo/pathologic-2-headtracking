using System;
using System.Collections.Generic;
using BepInEx;
using CameraUnlock.Core.Config;
using CameraUnlock.Core.Data;
using CameraUnlock.Core.Processing;
using CameraUnlock.Core.Protocol;
using CameraUnlock.Core.Tracking;
using CameraUnlock.Core.Unity.Rendering;
using CameraUnlock.Core.Unity.Tracking;
using CameraUnlock.Core.Unity.UI;
using Pathologic2HeadTracking.Aim;
using Pathologic2HeadTracking.CameraRig;
using Pathologic2HeadTracking.Config;
using Pathologic2HeadTracking.Diagnostics;
using Pathologic2HeadTracking.Game;
using UnityEngine;

namespace Pathologic2HeadTracking.Core
{
    /// <summary>
    /// Nothing here depends on running after Pathologic 2's own camera update, which
    /// finishes in EngineUpdateBehaviour.LateUpdate -> UpdateService.LateUpdate ->
    /// CameraService.ComputeUpdate. LateUpdate here only advances the tracker
    /// pipeline; the camera transform is read in Camera.onPreCull and in OnGUI, both
    /// of which run after every LateUpdate in the frame. That matters because
    /// [DefaultExecutionOrder] cannot help: it is baked into a build's script
    /// execution order at build time, and an assembly loaded into a shipped game
    /// after the fact is never in that table.
    /// </summary>
    [BepInPlugin(PluginGUID, PluginName, PluginVersion)]
    public class HeadTrackingPlugin : BaseUnityPlugin
    {
        public const string PluginGUID = "com.cameraunlock.pathologic2.headtracking";
        public const string PluginName = "Pathologic 2 Head Tracking";
        public const string PluginVersion = "0.0.0";

        private const float StartupNotificationSeconds = 4f;
        private const float StatusNotificationSeconds = 1.5f;
        private const float ConfigNotificationSeconds = 8f;
        private const int ReticleBaseSizeAt1080p = 6;
        private const int ReticleOutlineWidthAt1080p = 2;
        private const int TrackingModeCount = 3;

        // The lookups that cannot be done at startup are polled on this interval
        // rather than every frame. Each one walks the loaded assemblies, and none is
        // worth a frame's cost: the slowest consequence of the delay is the lean
        // clamp arming half a second into a 1.5s gameplay warmup.
        private const float DeferredResolveIntervalSeconds = 0.5f;

        public bool TrackingEnabled { get; private set; }

        // Pathologic 2's camera pitches the opposite way to the tracker's convention: Unity's
        // Euler angles are positive-clockwise about +X, so ViewMatrixModifier's
        // Quaternion.Euler(pitch, ...) turns the view DOWN for a positive pitch. Measured, not
        // assumed: holding a +20 wire pitch with no inversion logged applied[turnU=-0.342],
        // which is sin(-20 degrees). Yaw and roll pass through, the triple the-forest,
        // easy-delivery-co, outer-wilds and superliminal ship for the same controller; the-forest
        // records that deriving it from the tracker's wire frame gave the opposite for yaw and
        // roll and was wrong in game.
        private static readonly SensitivitySettings RotationAxes =
            new SensitivitySettings(1f, 1f, 1f, invertYaw: false, invertPitch: true, invertRoll: false);

        private Pathologic2Config _config;
        private ConfigOwner<Pathologic2Config> _configOwner;
        private readonly List<string> _configMessages = new List<string>();
        private OpenTrackReceiver _receiver;
        private TrackingProcessor _processor;
        private PoseInterpolator _interpolator;
        private PositionProcessor _positionProcessor;
        private PositionInterpolator _positionInterpolator;
        private ViewMatrixTrackingController _cameraController;
        private GameStateDetector _gameStateDetector;
        private InputHandler _inputHandler;
        private NotificationUI _notificationUI;
        private IMGUIReticle _aimReticle;
        private ReticlePlacer _reticlePlacer;
        private StockPrompt _stockPrompt;
        private AimTrace _aimTrace;
        private LeanClampController _leanClamp;
        private AdditionalCameraMirror _additionalCameras;
        private ZoomFactorTracker _zoom;
        private AimGeometryLog _aimGeometryLog;
        private SceneSurvey _sceneSurvey;
        private WindowCentering _windowCentering;
        private FrameTimingLog _frameTiming;
        private TrackerConnectionMonitor _connectionMonitor;

        private TrackingMode _trackingMode;
        private bool _initialized;

        private float _nextDeferredResolveTime;
        private Action<string> _logInfo;
        private Action<string> _logWarning;

        private void Awake()
        {
            Logger.LogInfo(PluginName + " v" + PluginVersion + " initializing...");

            LoadConfig();
            if (_config.LogFrameTiming) _frameTiming = new FrameTimingLog(Logger);

            // Held rather than written at each call site. The game reflection resolve
            // is retried until it takes, and a lambda there would allocate a fresh
            // pair of delegates on every attempt.
            _logInfo = msg => Logger.LogInfo(msg);
            _logWarning = msg => Logger.LogWarning(msg);
            GameReflection.Initialize(_logInfo, _logWarning);

            _windowCentering = new WindowCentering(Logger);
            _sceneSurvey = new SceneSurvey(Logger);
            _gameStateDetector = new GameStateDetector();
            _gameStateDetector.StateChanged += OnGameStateChanged;

            // Built before the pipeline that reads it, so the closure below can never
            // resolve a null. The camera is reached lazily for the same reason: the
            // controller that owns it does not exist yet.
            _zoom = new ZoomFactorTracker(
                () => _cameraController.MainCamera, _gameStateDetector, Logger);

            PositionSettings basePositionSettings = BuildPipeline();
            BuildCameraController();

            _leanClamp = new LeanClampController(
                _cameraController, _positionProcessor, basePositionSettings, Logger);

            BuildInput();
            BuildUI();

            _connectionMonitor = new TrackerConnectionMonitor(_receiver, _config, _notificationUI, Logger);

            _aimGeometryLog = new AimGeometryLog(
                Logger, _cameraController, _reticlePlacer, _leanClamp, _zoom);

            bool listening = _receiver.Start(_config.UdpPort);
            TrackingEnabled = _config.EnableOnStartup;
            _initialized = true;

            Logger.LogInfo(PluginName + " initialized. Tracking "
                           + (TrackingEnabled ? "enabled" : "disabled"));
            // Only claim the socket when the bind took. A failed Start() leaves the
            // receiver polling for the port, and it has already logged why; printing
            // "Listening on ..." underneath that contradicts it and sends the player
            // looking at their tracker instead of the port.
            if (listening)
                Logger.LogInfo("Listening on UDP port " + _config.UdpPort);

            if (_config.ShowStartupNotification)
            {
                string status = TrackingEnabled ? "Head Tracking: ON" : "Head Tracking: OFF";
                _notificationUI.ShowNotification(status + "\n" + _inputHandler.HotkeySummary,
                    StartupNotificationSeconds);
            }

            foreach (string message in _configMessages)
            {
                _notificationUI.ShowNotification(message, NotificationType.Warning, ConfigNotificationSeconds);
            }
            _configMessages.Clear();
        }

        /// <summary>
        /// The settings live in BepInEx\config\CameraUnlock.ini, read and written by core's config
        /// owner, with rows set to default following the player's Defaults.ini. Nothing is bound
        /// through BepInEx's ConfigFile at runtime, so ConfigurationManager does not list them.
        /// The plugin's .cfg, which earlier builds read, is imported once while CameraUnlock.ini is
        /// absent and never written.
        /// </summary>
        private void LoadConfig()
        {
            _configOwner = new ConfigOwner<Pathologic2Config>(
                Pathologic2ConfigOwner.Options(Config, DefaultsFile.PerUser(), message =>
                {
                    Logger.LogWarning(message);
                    _configMessages.Add(message);
                }));
            ConfigLoadResult<Pathologic2Config> loaded = _configOwner.Load();
            bool usable = loaded.Status == ConfigLoadStatus.Canonical
                          || loaded.Status == ConfigLoadStatus.Migrated
                          || loaded.Status == ConfigLoadStatus.Created;
            WriteConfigLog(loaded.Log, loaded.Diagnostics, usable);
            Logger.LogInfo("Config: " + loaded.Status);

            // The published build did not load at all on a .cfg BepInEx refused to read.
            if (loaded.Status == ConfigLoadStatus.LegacyRefused)
            {
                throw new InvalidOperationException(loaded.Reason);
            }
            _config = loaded.Config;
        }

        // The owner writes each diagnostic as "<path>: <description>" among lines that only report
        // what it did, so the complaints are picked out by their text.
        private void WriteConfigLog(IEnumerable<string> lines, IEnumerable<CanonicalDiagnostic> diagnostics, bool usable)
        {
            var complaints = new HashSet<string>();
            foreach (CanonicalDiagnostic diagnostic in diagnostics) complaints.Add(diagnostic.Describe());
            foreach (string line in lines)
            {
                bool complaint = false;
                foreach (string c in complaints)
                {
                    if (line.EndsWith(c, StringComparison.Ordinal)) complaint = true;
                }
                if (usable && !complaint) Logger.LogInfo(line);
                else Logger.LogWarning(line);
            }
        }

        /// <summary>
        /// Called after a toggle has applied its new value. A save that fails is logged and the
        /// session keeps the new value.
        /// </summary>
        private void SaveConfig(Action<Pathologic2Config> change)
        {
            ConfigSaveResult saved = _configOwner.Save(change);
            if (saved.Status == ConfigSaveStatus.Saved)
            {
                foreach (string line in saved.Log) Logger.LogInfo(line);
                return;
            }
            foreach (string line in saved.Log) Logger.LogWarning(line);
            Logger.LogWarning("Config not saved (" + saved.Status + "): " + saved.Reason + " The change applies to this session only.");
        }

        /// <summary>
        /// Builds the tracker pipeline and returns the position settings before the
        /// lean clamp scales them, which is what the clamp measures its allowance
        /// against.
        /// </summary>
        private PositionSettings BuildPipeline()
        {
            _receiver = new OpenTrackReceiver();
            _receiver.Log = _logInfo;

            _processor = new TrackingProcessor
            {
                LocalSmoothing = _config.LocalSmoothing,
                RemoteSmoothing = _config.RemoteSmoothing,
                Sensitivity = RotationAxes,
                Deadzone = DeadzoneSettings.None
            };
            _interpolator = new PoseInterpolator();

            // x is inverted, y and z are not - the same triple eleven sibling Unity
            // mods ship, and inverted for the same reason yaw and roll are not: the
            // lateral axis arrives mirrored.
            //
            // z: the trackers' +Z points out the back of the head, which is the backward
            // lean, and the processor also calls negative z forward - so they agree
            // without a flip. Inverting here instead of at the camera would land ahead
            // of the processor's clamp and hand the forward lean the 0.10m backward
            // budget. ViewMatrixModifier does the transform-space flip itself.
            PositionSettings limits = _config.Position;
            PositionSettings basePositionSettings = new PositionSettings(
                1f, 1f, 1f,
                limits.LimitX, limits.LimitY, limits.LimitYDown, limits.LimitZ, limits.LimitZBack,
                _config.LocalSmoothing,
                _config.RemoteSmoothing,
                invertX: true, invertY: false, invertZ: false);

            _positionProcessor = new PositionProcessor
            {
                Settings = basePositionSettings
            };
            _positionInterpolator = new PositionInterpolator();

            return basePositionSettings;
        }

        private void BuildCameraController()
        {
            var trackingSource = new ZoomCompensatedSource(_receiver, () => _zoom.Factor, _logWarning);

            _cameraController = new ViewMatrixTrackingController(
                trackingSource, _processor, _interpolator,
                _positionProcessor, _positionInterpolator,
                () => GameReflection.MainCamera);
            _cameraController.WorldSpaceYaw = _config.WorldSpaceYaw;

            // Seed the mode from config so the first cycle press moves away from the current mode
            // rather than back to it. The table reads a pair that names no mode (both off) as its
            // defaults, so the pair always decodes.
            SetTrackingMode(TrackingModeChannels.Decode(_config.RotationEnabled, _config.PositionEnabled).Value);
            _cameraController.Enable();

            // After the controller, so its callback is first on Camera.onPreCull.
            _additionalCameras = new AdditionalCameraMirror(_cameraController);
            _additionalCameras.Enable();
        }

        private void BuildInput()
        {
            _inputHandler = new InputHandler(_config, Logger);
            _inputHandler.OnTogglePressed += HandleToggle;
            _inputHandler.OnCycleTrackingModePressed += HandleCycleTrackingMode;
            _inputHandler.OnToggleYawModePressed += HandleToggleYawMode;
        }

        private void BuildUI()
        {
            _notificationUI = new NotificationUI();

            _reticlePlacer = new ReticlePlacer(_cameraController, _gameStateDetector);

            _stockPrompt = new StockPrompt(_reticlePlacer);
            _stockPrompt.Enable();

            _aimReticle = gameObject.AddComponent<IMGUIReticle>();
            _aimReticle.Style = ReticleStyle.Dot;
            _aimReticle.BaseSizeAt1080p = ReticleBaseSizeAt1080p;
            _aimReticle.OutlineWidthAt1080p = ReticleOutlineWidthAt1080p;
            _aimReticle.ReticleColor = Color.white;
            _aimReticle.OutlineColor = Color.black;
            _aimReticle.IsVisible = true;
            _aimReticle.Initialize(_reticlePlacer.TryGetScreenPosition);
        }

        private void Update()
        {
            if (!_initialized) return;

            _frameTiming?.BeginFrame();
            long started = _frameTiming == null ? 0 : System.Diagnostics.Stopwatch.GetTimestamp();

            _windowCentering.Update();
            _inputHandler.CheckInput();
            _gameStateDetector.Update();
            _notificationUI.Update();
            _connectionMonitor.Update();
            PollDeferredResolves();
            _leanClamp.FlushLog();
            _frameTiming?.EndUpdate(started);
        }

        /// <summary>
        /// The lookups that can only succeed once the game has loaded further than the
        /// chainloader takes it. Each latches on success, so this settles into two
        /// field tests a tick.
        /// </summary>
        private void PollDeferredResolves()
        {
            if (Time.realtimeSinceStartup < _nextDeferredResolveTime) return;
            _nextDeferredResolveTime = Time.realtimeSinceStartup + DeferredResolveIntervalSeconds;

            // The game types only exist once Assembly-CSharp has loaded its scene, so
            // the resolve attempt in Awake can legitimately come up empty.
            GameReflection.Initialize(_logInfo, _logWarning);
            EnsurePhysicsLayersResolved();
            if (_config.LogSceneSurvey && _gameStateDetector.IsGameplayActive)
                _sceneSurvey.WriteOnce();
        }

        /// <summary>
        /// The layer allow-lists are resolved by name, and LayerMask.NameToLayer only
        /// answers once the scene's tag manager is live. Deferred to the first frame a
        /// world is loaded, and the full layer table is logged alongside so the
        /// configured names can be checked against what this build actually defines.
        /// </summary>
        private void EnsurePhysicsLayersResolved()
        {
            if (_aimTrace != null || !GameReflection.Resolved) return;
            if (GameReflection.MainCamera == null) return;

            _aimTrace = new AimTrace(string.Join(",", _config.AimLayers), string.Join(",", _config.AimNpcHitLayers));
            _reticlePlacer.AimTrace = _aimTrace;
            _aimGeometryLog.AimTrace = _aimTrace;

            LayerMaskResolver collisionLayers = LayerMaskResolver.Resolve(string.Join(",", _config.CollisionLayers));
            _leanClamp.Arm(
                collisionLayers.Mask,
                _config.CollisionMargin,
                _config.CollisionReleaseSmoothing);

            Logger.LogInfo("Physics layers in this build: " + LayerMaskResolver.DescribeAllLayers());
            Logger.LogInfo("Aim layers: " + _aimTrace.ResolvedLayerNames);
            Logger.LogInfo("Aim NPC hit layers: " + _aimTrace.ResolvedNpcHitLayerNames);
            Logger.LogInfo("Collision layers: " + collisionLayers.Resolved);
            if (_aimTrace.UnknownLayerNames.Length > 0)
                Logger.LogWarning("Aim layer names not defined by this build, skipped: " + _aimTrace.UnknownLayerNames);
            if (collisionLayers.Unknown.Length > 0)
                Logger.LogWarning("Collision layer names not defined by this build, skipped: " + collisionLayers.Unknown);
            if (!_aimTrace.HasMask)
                Logger.LogWarning("Aim layer mask is empty - the reticle falls back to the aim direction.");

            if (_config.CollisionEnabled && !_leanClamp.HasMask)
                Logger.LogWarning("Collision layer mask is empty - the lean clamp cannot run.");
        }

        private void LateUpdate()
        {
            if (!_initialized) return;
            long started = _frameTiming == null ? 0 : System.Diagnostics.Stopwatch.GetTimestamp();

            _zoom.Update();

            bool shouldTrack = TrackingEnabled && _gameStateDetector.IsTrackingActive;

            // Gated on the receiver as well as the verdict, because the controller
            // applies no lean while the tracker is silent and the clamp has to reset
            // on any frame that applies none. Without it the allowance freezes at the
            // last leaned value, the sweep keeps running against a frozen direction,
            // and the log reports frames of contact while nothing at all is leaning.
            _leanClamp.Apply(
                shouldTrack && _receiver.IsReceiving,
                _config.CollisionEnabled);

            _cameraController.ProcessFrame(shouldTrack);
            _frameTiming?.EndLateUpdate(started);
        }

        private void OnGUI()
        {
            long started = _frameTiming == null ? 0 : System.Diagnostics.Stopwatch.GetTimestamp();
            _notificationUI?.Draw();

            if (_initialized) _reticlePlacer.Refresh();

            if (_initialized && _config.LogAimGeometry)
                _aimGeometryLog.Write();
            _frameTiming?.EndGUI(started);
        }

        private void OnDestroy()
        {
            Logger.LogInfo(PluginName + " shutting down...");

            if (_inputHandler != null)
            {
                _inputHandler.OnTogglePressed -= HandleToggle;
                _inputHandler.OnCycleTrackingModePressed -= HandleCycleTrackingMode;
                _inputHandler.OnToggleYawModePressed -= HandleToggleYawMode;
            }
            if (_gameStateDetector != null)
                _gameStateDetector.StateChanged -= OnGameStateChanged;

            _stockPrompt?.Disable();
            _additionalCameras?.Disable();
            _cameraController?.Disable();
            _receiver?.Dispose();
        }

        /// <summary>Turns head tracking on or off for this session. Never saved.</summary>
        private void HandleToggle()
        {
            TrackingEnabled = !TrackingEnabled;
            if (TrackingEnabled)
            {
                _cameraController.OnTrackingEnabled();
                _notificationUI.ShowTrackingEnabled();
                Logger.LogInfo("Head tracking enabled");
            }
            else
            {
                _cameraController.OnTrackingDisabled();
                _stockPrompt.Restore();
                _notificationUI.ShowTrackingDisabled();
                Logger.LogInfo("Head tracking disabled");
            }
        }

        private void HandleCycleTrackingMode()
        {
            SetTrackingMode((TrackingMode)(((int)_trackingMode + 1) % TrackingModeCount));

            string label = "Tracking: " + _trackingMode.Description();
            _notificationUI.ShowNotification(label, NotificationType.Info, StatusNotificationSeconds);
            Logger.LogInfo(label);

            bool rotation = _cameraController.RotationEnabled;
            bool position = _cameraController.PositionEnabled;
            SaveConfig(c =>
            {
                c.RotationEnabled = rotation;
                c.PositionEnabled = position;
            });
        }

        private void SetTrackingMode(TrackingMode mode)
        {
            _trackingMode = mode;
            bool rotation, position;
            TrackingModeChannels.Encode(mode, out rotation, out position);
            _cameraController.RotationEnabled = rotation;
            _cameraController.PositionEnabled = position;
        }

        private void HandleToggleYawMode()
        {
            _cameraController.WorldSpaceYaw = !_cameraController.WorldSpaceYaw;
            _notificationUI.ShowNotification(
                _cameraController.WorldSpaceYaw ? "Yaw: World-locked" : "Yaw: Camera-local",
                NotificationType.Info,
                StatusNotificationSeconds);
            Logger.LogInfo("Yaw mode: " + (_cameraController.WorldSpaceYaw ? "world-locked" : "camera-local"));

            bool worldSpaceYaw = _cameraController.WorldSpaceYaw;
            SaveConfig(c => c.WorldSpaceYaw = worldSpaceYaw);
        }

        private void OnGameStateChanged(GameState newState)
        {
            Logger.LogInfo("Game state: " + newState + " (camera=" + _gameStateDetector.CameraKind + ")");

            if (newState == GameState.Loading) _sceneSurvey.Rearm();

            // No fade back in. Every screen that ends gameplay here replaces the view
            // (map, inventory, dialogue camera), so the player never sees the untracked
            // frame the fade would start from - only the view drifting onto their head.
            if (!GameStateRules.AllowsTracking(newState))
            {
                _cameraController.ResetState(fadeInOnResume: false);
                _leanClamp.Reset();
                _stockPrompt.Restore();
            }
        }
    }
}
