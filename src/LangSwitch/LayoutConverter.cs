using System;
using System.Text;

namespace LangSwitch
{
    /// <summary>
    /// Converts text between two keymaps by physical key position. Every
    /// character must sit on a key the source keymap can produce; the result
    /// is the paired keymap's character at the same key and shift state, with
    /// letter case preserved. Dead keys in the target keymap compose with the
    /// letter that follows; anything else makes the conversion unavailable
    /// (designs D2 and D8).
    /// </summary>
    public static class LayoutConverter
    {
        /// <summary>
        /// Reads text in the source keymap and produces the target keymap's
        /// characters at the same key positions. Returns false when a
        /// character is not on a convertible key of the pair or a dead key
        /// cannot be composed; the text is then left unchanged by callers.
        /// </summary>
        public static bool TryConvert(string text, Keymap source, Keymap target, out string result)
        {
            result = null;
            if (text == null) throw new ArgumentNullException("text");
            if (source == null || target == null) throw new ArgumentNullException(source == null ? "source" : "target");
            if (text.Length == 0) { result = text; return true; }
            StringBuilder converted = new StringBuilder(text.Length);
            for (int i = 0; i < text.Length; i++)
            {
                int scanCode, shiftState;
                bool upperInSource;
                if (!source.TryLocate(text[i], out scanCode, out shiftState, out upperInSource))
                    return false;
                if (!source.IsConvertibleKey(scanCode) && !target.IsConvertibleKey(scanCode))
                    return false;
                char targetCharacter = target.GetCharacter(scanCode, shiftState);
                if (targetCharacter == '\0') return false;
                if (target.IsDeadKey(scanCode, shiftState))
                {
                    // A dead key composes only with the letter that follows;
                    // otherwise the conversion is unavailable (fail closed).
                    if (i + 1 >= text.Length) return false;
                    int nextScan, nextShift;
                    bool nextUpper;
                    if (!source.TryLocate(text[i + 1], out nextScan, out nextShift, out nextUpper)) return false;
                    if (!source.IsConvertibleKey(nextScan) && !target.IsConvertibleKey(nextScan)) return false;
                    char nextTarget = target.GetCharacter(nextScan, nextShift);
                    char composed;
                    if (!DeadKeys.TryCompose(targetCharacter, nextTarget, out composed)) return false;
                    converted.Append(nextUpper ? Char.ToUpperInvariant(composed) : composed);
                    i++;
                    continue;
                }
                converted.Append(upperInSource ? Char.ToUpperInvariant(targetCharacter) : targetCharacter);
            }
            result = converted.ToString();
            return true;
        }
    }
}
