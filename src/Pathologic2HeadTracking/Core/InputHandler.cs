using System;
using CameraUnlock.Core.Input;
using CameraUnlock.Core.Unity.Extensions;
using Pathologic2HeadTracking.Config;
using UnityEngine;

namespace Pathologic2HeadTracking.Core
{
    /// <summary>
    /// Polls the hotkey lists from CameraUnlock.ini. Every entry of a list fires its action, the
    /// Ctrl+Shift chords included.
    /// </summary>
    public sealed class InputHandler
    {
        private readonly KeyBinding[] _toggleKeys;
        private readonly KeyBinding[] _cycleTrackingModeKeys;
        private readonly KeyBinding[] _yawModeKeys;

        public event Action OnTogglePressed;
        public event Action OnCycleTrackingModePressed;
        public event Action OnToggleYawModePressed;

        /// <summary>The bound keys, for the startup notification.</summary>
        public string HotkeySummary { get; }

        public InputHandler(Pathologic2Config config)
        {
            _toggleKeys = HotkeyList.Parse(config.ToggleKeyName);
            _cycleTrackingModeKeys = HotkeyList.Parse(config.CycleTrackingModeKeyName);
            _yawModeKeys = HotkeyList.Parse(config.YawModeKeyName);
            HotkeySummary =
                "[" + config.ToggleKeyName + "] Toggle, " +
                "[" + config.CycleTrackingModeKeyName + "] Cycle Mode, " +
                "[" + config.YawModeKeyName + "] Yaw";
        }

        public void CheckInput()
        {
            // Common case: nothing pressed this frame. Skip the key probes behind it.
            if (!Input.anyKeyDown)
                return;

            if (KeyBindingInput.IsTriggered(_toggleKeys)) OnTogglePressed?.Invoke();
            if (KeyBindingInput.IsTriggered(_cycleTrackingModeKeys)) OnCycleTrackingModePressed?.Invoke();
            if (KeyBindingInput.IsTriggered(_yawModeKeys)) OnToggleYawModePressed?.Invoke();
        }
    }
}
