using System;
using System.Collections.Generic;
using System.Text;

namespace LangSwitch
{
    /// <summary>Converts characters by their position on US QWERTY / Russian ЙЦУКЕН.</summary>
    public static class LayoutConverter
    {
        private static readonly Dictionary<char, char> EnglishToRussian = BuildMap(
            "qwertyuiop[]asdfghjkl;'zxcvbnm,./`",
            "йцукенгшщзхъфывапролджэячсмитьбю.ё");
        private static readonly Dictionary<char, char> RussianToEnglish = Reverse(EnglishToRussian);

        private static Dictionary<char, char> BuildMap(string source, string target)
        {
            if (source.Length != target.Length) throw new InvalidOperationException("Key maps must have equal lengths.");
            Dictionary<char, char> map = new Dictionary<char, char>();
            for (int i = 0; i < source.Length; i++)
            {
                map[source[i]] = target[i];
                char upperSource = Char.ToUpperInvariant(source[i]);
                if (upperSource != source[i])
                    map[upperSource] = Char.ToUpperInvariant(target[i]);
            }
            return map;
        }

        private static Dictionary<char, char> Reverse(Dictionary<char, char> map)
        {
            Dictionary<char, char> reverse = new Dictionary<char, char>();
            foreach (KeyValuePair<char, char> pair in map)
                reverse.Add(pair.Value, pair.Key);
            return reverse;
        }

        public static string EnglishToRussianText(string text) { return Convert(text, EnglishToRussian); }
        public static string RussianToEnglishText(string text) { return Convert(text, RussianToEnglish); }

        private static string Convert(string text, Dictionary<char, char> map)
        {
            if (text == null) throw new ArgumentNullException("text");
            StringBuilder result = new StringBuilder(text.Length);
            foreach (char c in text)
            {
                char converted;
                result.Append(map.TryGetValue(c, out converted) ? converted : c);
            }
            return result.ToString();
        }
    }
}
