using System;
using System.Collections.Generic;
using CameraUnlock.Core.Input;
using UnityEngine;

namespace Pathologic2HeadTracking.Config
{
    /// <summary>
    /// The bindings the mod polls for one hotkey list, read one item at a time.
    /// </summary>
    public static class HotkeyList
    {
        /// <exception cref="FormatException">An item is neither a key binding nor a KeyCode.</exception>
        public static KeyBinding[] Parse(string text)
        {
            var bindings = new List<KeyBinding>();
            foreach (string raw in text.Split(','))
            {
                string item = raw.Trim();
                KeyBinding[] parsed;
                string error;
                if (KeyBindings.TryParse(item, out parsed, out error))
                {
                    bindings.AddRange(parsed);
                    continue;
                }
                // A legacy import the owner deferred hands over a KeyCode that core has no name
                // for, written as the enum's own text. The published build polled that KeyCode
                // alone and the Ctrl+Shift chord beside it, so both stay bound.
                KeyCode key;
                try
                {
                    key = (KeyCode)Enum.Parse(typeof(KeyCode), item);
                }
                catch (ArgumentException)
                {
                    throw new FormatException("\"" + item + "\" in \"" + text + "\" is neither a key binding (" + error + ") nor a KeyCode");
                }
                bindings.Add(new KeyBinding(KeyModifiers.None, (int)key));
            }
            return bindings.ToArray();
        }
    }
}
