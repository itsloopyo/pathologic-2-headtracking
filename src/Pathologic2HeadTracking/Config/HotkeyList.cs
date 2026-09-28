using System;
using CameraUnlock.Core.Input;

namespace Pathologic2HeadTracking.Config
{
    /// <summary>
    /// The bindings the mod polls for one hotkey list.
    /// </summary>
    public static class HotkeyList
    {
        /// <summary>
        /// The table's hotkey codec has read every list of a loaded file, and the legacy import
        /// writes only key lists, so a list that does not parse is a bug.
        /// </summary>
        /// <exception cref="FormatException"><paramref name="text"/> is not a hotkey list.</exception>
        public static KeyBinding[] Parse(string text)
        {
            KeyBinding[] bindings;
            string error;
            if (!KeyBindings.TryParse(text, out bindings, out error))
            {
                throw new FormatException("\"" + text + "\" is not a hotkey list: " + error);
            }
            return bindings;
        }
    }
}
