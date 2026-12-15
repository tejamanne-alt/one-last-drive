using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace OneLastDrive.Core
{
    /// <summary>
    /// The voiced lines (owner, 15 Dec 2026: "Complete the whole game, with all sub scenes and voices"). Every spoken
    /// line has a recorded clip, found by its speaker and its words (<see cref="Key"/>), so no line needs an id of its
    /// own. The clips are made by tools/voices from the script that tool dumps (docs/AUDIO.md, "Voiced lines"). Their
    /// lengths are loaded here, so a line on screen lasts as long as it takes to say; without them (the sims) a line
    /// lasts as long as its words always did.
    /// </summary>
    public static class Voicing
    {
        private static readonly Dictionary<string, float> _length = new Dictionary<string, float>();

        /// <summary>The clip's name: the speaker, and a hash of the speaker and the words (FNV-1a over UTF-8, the same
        /// in tools/voices/voices.py).</summary>
        public static string Key(Speaker who, string text)
        {
            string name = who.ToString();
            uint h = 2166136261;
            foreach (byte b in Encoding.UTF8.GetBytes(name + "|" + (text ?? "")))
            {
                h ^= b;
                unchecked { h *= 16777619; }
            }
            return name.ToLowerInvariant() + "_" + h.ToString("x8");
        }

        /// <summary>Whether a line has words to say: "..." and "(Say nothing.)" have none.</summary>
        public static bool Speakable(string text)
        {
            if (string.IsNullOrEmpty(text) || text.TrimStart().StartsWith("(")) return false;
            foreach (char c in text) if (char.IsLetterOrDigit(c)) return true;
            return false;
        }

        /// <summary>Loads the clips' lengths: one "key seconds" per line (Resources/Voices/lengths.txt).</summary>
        public static void Load(string table)
        {
            _length.Clear();
            if (string.IsNullOrEmpty(table)) return;
            foreach (var raw in table.Split('\n'))
            {
                var parts = raw.Trim().Split(' ');
                if (parts.Length == 2 && float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float s))
                    _length[parts[0]] = s;
            }
        }

        /// <summary>Whether a choice is words Cal says once it's picked: not an action in capitals ("BRAKE: look at
        /// June", "FLOOR IT"), and not "(Say nothing.)".</summary>
        public static bool Said(string choice)
        {
            if (!Speakable(choice)) return false;
            int end = 0;
            while (end < choice.Length && char.IsLetter(choice[end])) end++;
            string first = choice.Substring(0, end);
            return !(first.Length > 1 && first == first.ToUpperInvariant());
        }

        /// <summary>The pause between the sentences of a line voiced in parts.</summary>
        public const float Gap = 0.12f;

        /// <summary>Seconds the line takes to say: its clip, or its sentences' clips one after another; 0 when it has
        /// neither (or no lengths are loaded).</summary>
        public static float Length(Speaker who, string text)
        {
            if (_length.Count == 0 || string.IsNullOrEmpty(text)) return 0f;
            if (_length.TryGetValue(Key(who, text), out float s)) return s;
            var parts = Sentences(text);
            if (parts.Count < 2) return 0f;
            float sum = 0f;
            foreach (var p in parts)
            {
                if (!_length.TryGetValue(Key(who, p), out float l)) return 0f;
                sum += l + Gap;
            }
            return sum - Gap;
        }

        /// <summary>The sentences of a line, each with its end mark: a line made up at run time (the watch read aloud,
        /// "11:42. Right on it.") is voiced from its sentences' clips.</summary>
        public static List<string> Sentences(string text)
        {
            var list = new List<string>();
            if (string.IsNullOrEmpty(text)) return list;
            int start = 0;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                bool end = (c == '.' || c == '!' || c == '?') && (i + 1 == text.Length || text[i + 1] == ' ');
                if (!end) continue;
                string s = text.Substring(start, i + 1 - start).Trim();
                if (s.Length > 0) list.Add(s);
                start = i + 1;
            }
            if (start < text.Length && text.Substring(start).Trim().Length > 0) list.Add(text.Substring(start).Trim());
            return list;
        }
    }
}
