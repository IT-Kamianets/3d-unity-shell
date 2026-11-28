using System;
using System.Collections.Generic;
using UnityEngine;

namespace ITKamianets.Engine.Shell
{
    /// <summary>
    /// Every word the shell shows goes through here, keyed by its English text, so a game can show the shell in its own language
    /// or wording. Set <see cref="Translate"/> (for example from the game's own localization) or fill <see cref="Overrides"/>;
    /// anything neither answers stays English.
    /// <code>
    /// ShellText.Overrides["Play"] = "Грати";
    /// ShellText.Translate = english => MyLocalization.Get(english);
    /// </code>
    /// Some lines are built from pieces (" is available", " · checking…"): translate the pieces.
    /// </summary>
    public static class ShellText
    {
        /// <summary>Fixed replacements by English text. Checked before <see cref="Translate"/>.</summary>
        public static readonly Dictionary<string, string> Overrides = new Dictionary<string, string>();

        /// <summary>Called with the English text; return the text to show, or null or empty to keep the English.</summary>
        public static Func<string, string> Translate { get; set; }

        /// <summary>Raised when the game changes the language, so open screens can redraw. The shell's own screens redraw when shown.</summary>
        public static event Action Changed;

        /// <summary>The text to show for <paramref name="english"/>.</summary>
        public static string T(string english)
        {
            if (string.IsNullOrEmpty(english)) return english;
            if (Overrides.TryGetValue(english, out var fixedText) && !string.IsNullOrEmpty(fixedText)) return fixedText;
            var translated = Translate?.Invoke(english);
            return string.IsNullOrEmpty(translated) ? english : translated;
        }

        /// <summary>Tells open screens that the texts changed.</summary>
        public static void NotifyChanged() => Changed?.Invoke();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Overrides.Clear();
            Translate = null;
            Changed = null;
        }
    }
}
