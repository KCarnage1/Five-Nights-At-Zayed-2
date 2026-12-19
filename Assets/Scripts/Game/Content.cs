using System.Collections.Generic;
using UnityEngine;

namespace Fnaz.Game
{
    /// <summary>Night scripts: which recorded call plays, what the player is told to do, ending text.</summary>
    public static class Content
    {
        public sealed class NightInfo
        {
            public string Call;        // voice clip in Resources/Voice
            public string Goal;        // objective text at the top left
            public string Caption;     // fallback subtitle if no transcript exists
        }

        public static readonly NightInfo[] Nights =
        {
            new NightInfo { Call = "phone1", Goal = "Survive until 6 AM. Close the stage curtains.", Caption = "Phone guy: new rules. Keep the curtains closed, keep moving." },
            new NightInfo { Call = "phone2", Goal = "Survive until 6 AM. Watch the curtains and your battery.", Caption = "Phone guy: it was Abdulla's cafeteria, and it did not end well." },
            new NightInfo { Call = "phone3", Goal = "Survive until 6 AM. Do not stay still for long.", Caption = "Phone guy: don't hang up. It was him the whole time." },
            new NightInfo { Call = "phone4", Goal = "Survive until 6 AM. Nobody expected you to get this far.", Caption = "Phone guy: final night. I never expected you to make it this far." },
            new NightInfo { Call = "phone5a", Goal = "Go to the generator room and boot the power.", Caption = "Phone guy: I said last night was the final night. I was wrong." },
        };

        public static readonly string[] CurtainNames = { "Zayed's curtain", "Bubbles's curtain", "Taffy's curtain" };
        public static readonly string[] NightTitles = { "Night 1", "Night 2", "Night 3", "Night 4", "Night 5" };
        public static readonly string[] Clock = { "12 AM", "1 AM", "2 AM", "3 AM", "4 AM", "5 AM", "6 AM" };

        public static readonly string[] CamelBarks = { "zayed1", "zayed2", "zayed3", "zayed7", "zayed8" };
        public static readonly string[] CatBarks = { "bonnie1", "bonnie2", "bonnie4" };
        public static readonly string[] GoatBarks = { "foxy1", "foxy2", "foxy3", "foxy4" };
        public static readonly string[] FalconBarks = { "falcon_guard" };

        public const string EndingClip = "phone13";
        public static readonly string[] EndingFollowUp = { "phone6_15", "phone6_16" };

        /// <summary>Loads Resources/Captions.txt ("clip|text" lines) written from the voice transcripts.</summary>
        static Dictionary<string, string> caps;
        public static string Caption(string clip, string fallback)
        {
            if (caps == null)
            {
                caps = new Dictionary<string, string>();
                var ta = Resources.Load<TextAsset>("Captions");
                if (ta != null) foreach (var line in ta.text.Split('\n')) { int i = line.IndexOf('|'); if (i > 0) caps[line.Substring(0, i).Trim()] = line.Substring(i + 1).Trim(); }
            }
            string v; return caps.TryGetValue(clip, out v) && v.Length > 0 ? v : fallback;
        }

        /// <summary>Exact caption timings taken from the FNAZ 1 game's own subtitle data (Resources/CaptionsTimed.txt: "clip|start|text"). Empty when a clip has none.</summary>
        public static List<KeyValuePair<string, float>> Timed(string clip, float clipLen)
        {
            var res = new List<KeyValuePair<string, float>>(); var starts = new List<float>(); var texts = new List<string>();
            var ta = Resources.Load<TextAsset>("CaptionsTimed");
            if (ta != null) foreach (var line in ta.text.Split('\n'))
            {
                var p = line.Split(new[] { '|' }, 3); float t; if (p.Length < 3 || p[0].Trim() != clip || !float.TryParse(p[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out t)) continue;
                starts.Add(t); texts.Add(p[2].Trim());
            }
            for (int i = 0; i < texts.Count; i++) res.Add(new KeyValuePair<string, float>(texts[i], (i + 1 < starts.Count ? starts[i + 1] : Mathf.Max(starts[i] + 2f, clipLen)) - starts[i]));
            return res;
        }

        /// <summary>Splits a transcript into sentence chunks timed across the clip length.</summary>
        public static List<KeyValuePair<string, float>> Chunks(string text, float seconds)
        {
            var res = new List<KeyValuePair<string, float>>(); if (string.IsNullOrEmpty(text)) return res;
            var parts = new List<string>(); string cur = "";
            foreach (string w in text.Split(' '))
            {
                cur += (cur.Length > 0 ? " " : "") + w;
                if (cur.Length > 70 || w.EndsWith(".") || w.EndsWith("?") || w.EndsWith("!")) { if (cur.Length > 24 || w.EndsWith(".") ) { parts.Add(cur); cur = ""; } }
            }
            if (cur.Length > 0) parts.Add(cur);
            int total = 0; foreach (var p in parts) total += p.Length + 8;
            foreach (var p in parts) res.Add(new KeyValuePair<string, float>(p, seconds * (p.Length + 8) / Mathf.Max(1, total)));
            return res;
        }

        public static string[] Voices(string prefix)
        {
            var all = Resources.LoadAll<AudioClip>("Voice"); var l = new List<string>();
            foreach (var c in all) if (c.name.StartsWith(prefix)) l.Add(c.name);
            return l.ToArray();
        }
    }
}
