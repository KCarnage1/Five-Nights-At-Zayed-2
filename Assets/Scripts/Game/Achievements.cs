using System.Collections.Generic;
using UnityEngine;

namespace Fnaz.Game
{
    /// <summary>Achievements: saved in PlayerPrefs, with an animated unlock popup and a progress screen.</summary>
    public static class Achievements
    {
        public sealed class Def { public string Id, Name, Desc; public int Goal = 1; public bool Secret; }

        public static readonly Def[] List =
        {
            new Def { Id = "first",    Name = "First Shift",        Desc = "Survive Night 1." },
            new Def { Id = "five",     Name = "Five Nights",        Desc = "Survive Night 5." },
            new Def { Id = "curtains", Name = "Curtain Call",       Desc = "Pull a curtain tight 15 times.", Goal = 15 },
            new Def { Id = "lights",   Name = "Lights Out",         Desc = "Boot the generator on Night 5." },
            new Def { Id = "eyes",     Name = "Do Not Look",        Desc = "Meet the Falcon's eyes. He did warn you." },
            new Def { Id = "door",     Name = "Not Home",           Desc = "Hold the Falcon back with a shut door." },
            new Def { Id = "fumes",    Name = "On Fumes",           Desc = "Survive a night with under 5% power." },
            new Def { Id = "table",    Name = "Under the Table",    Desc = "Hide under a table while something walks past." },
            new Def { Id = "habit",    Name = "Creature of Habit",  Desc = "Hide in the same locker 3 times in one night." },
            new Def { Id = "cheers",   Name = "Cheers",             Desc = "Throw a glass and send something to investigate." },
            new Def { Id = "breath",   Name = "Out of Breath",      Desc = "Run your stamina dry 10 times.", Goal = 10 },
            new Def { Id = "camper",   Name = "Camper",             Desc = "Stay in one spot until the Cat comes for you." },
            new Def { Id = "tech",     Name = "Technician",         Desc = "Fix 3 power faults in a single night." },
            new Def { Id = "sane",     Name = "Keep It Together",   Desc = "Survive Night 5 with sanity above 50%." },
            new Def { Id = "calls",    Name = "Good Listener",      Desc = "Pick up the phone on every night.", Goal = 5 },
            new Def { Id = "maxed",    Name = "Maxed Out",          Desc = "Survive a Custom Night with everyone at 20." },
            new Def { Id = "ending",   Name = "The Confession",     Desc = "Hear the whole truth.", Secret = true },
        };

        static readonly Dictionary<string, long> have = new Dictionary<string, long>();
        static readonly Dictionary<string, int> prog = new Dictionary<string, int>();
        static bool loaded;
        public struct Toast { public Def D; public float T; }
        public static readonly Queue<Def> Pending = new Queue<Def>();
        public static System.Action<Def> OnUnlock;

        static void Load()
        {
            if (loaded) return; loaded = true;
            try
            {
                foreach (string part in PlayerPrefs.GetString("fnaz_ach", "").Split(';'))
                { var kv = part.Split(':'); if (kv.Length == 2) { long t; if (long.TryParse(kv[1], out t)) have[kv[0]] = t; } }
                foreach (string part in PlayerPrefs.GetString("fnaz_prog", "").Split(';'))
                { var kv = part.Split(':'); if (kv.Length == 2) { int n; if (int.TryParse(kv[1], out n)) prog[kv[0]] = n; } }
            }
            catch { }
        }
        static void Save()
        {
            try
            {
                var a = new List<string>(); foreach (var kv in have) a.Add(kv.Key + ":" + kv.Value);
                var p = new List<string>(); foreach (var kv in prog) p.Add(kv.Key + ":" + kv.Value);
                PlayerPrefs.SetString("fnaz_ach", string.Join(";", a.ToArray())); PlayerPrefs.SetString("fnaz_prog", string.Join(";", p.ToArray())); PlayerPrefs.Save();
            }
            catch { }
        }

        public static Def Find(string id) { foreach (var d in List) if (d.Id == id) return d; return null; }
        public static bool Has(string id) { Load(); return have.ContainsKey(id); }
        public static int Progress(string id) { Load(); int n; return prog.TryGetValue(id, out n) ? n : (Has(id) ? Find(id).Goal : 0); }
        public static int Count { get { Load(); return have.Count; } }

        public static void Unlock(string id)
        {
            Load(); if (have.ContainsKey(id)) return; var d = Find(id); if (d == null) return;
            have[id] = System.DateTime.UtcNow.Ticks; prog[id] = d.Goal; Save(); Pending.Enqueue(d); if (OnUnlock != null) OnUnlock(d);
        }

        /// <summary>Counts toward a multi-step achievement; unlocks it when the goal is reached.</summary>
        public static void Add(string id, int n = 1)
        {
            Load(); if (have.ContainsKey(id)) return; var d = Find(id); if (d == null) return;
            int cur = Progress(id) + n; prog[id] = cur; if (cur >= d.Goal) Unlock(id); else Save();
        }

        /// <summary>Marks one distinct value (e.g. a night number) as seen; unlocks when that many distinct values exist.</summary>
        public static void AddDistinct(string id, int value)
        {
            Load(); if (have.ContainsKey(id)) return; int bit = 1 << value; int mask; prog.TryGetValue(id + "_m", out mask);
            if ((mask & bit) != 0) return; mask |= bit; prog[id + "_m"] = mask; int c = 0; for (int m = mask; m != 0; m >>= 1) c += m & 1;
            prog[id] = c; if (c >= Find(id).Goal) Unlock(id); else Save();
        }
        public static void ResetAll() { have.Clear(); prog.Clear(); loaded = true; try { PlayerPrefs.DeleteKey("fnaz_ach"); PlayerPrefs.DeleteKey("fnaz_prog"); } catch { } }
    }

    /// <summary>Unlock popup (slides in with a bounce, shine sweep, sparkle burst) and the achievements screen.</summary>
    public sealed class AchUi
    {
        const float In = 0.6f, Hold = 4.0f, Out = 0.45f;
        Achievements.Def cur; float t; Texture2D star, glow; readonly System.Random rnd = new System.Random(5);
        float[] sparkAng = new float[18], sparkSpd = new float[18], sparkSize = new float[18];
        public float ScreenT;
        GUIStyle nameSt, descSt, kickSt, cardName, cardDesc; Font titan;

        public AchUi()
        {
            star = MakeStar(96); glow = MakeGlow(64);
            for (int i = 0; i < sparkAng.Length; i++) { sparkAng[i] = (float)(rnd.NextDouble() * Mathf.PI * 2); sparkSpd[i] = 120f + (float)rnd.NextDouble() * 240f; sparkSize[i] = 8f + (float)rnd.NextDouble() * 16f; }
        }

        static Texture2D MakeStar(int n)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false); t.filterMode = FilterMode.Bilinear;
            var pts = new Vector2[10]; for (int i = 0; i < 10; i++) { float a = Mathf.PI / 2f + i * Mathf.PI / 5f; float r = (i % 2 == 0) ? 0.47f : 0.2f; pts[i] = new Vector2(0.5f + Mathf.Cos(a) * r, 0.5f + Mathf.Sin(a) * r); }
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                var p = new Vector2((x + 0.5f) / n, (y + 0.5f) / n); bool inside = false;
                for (int i = 0, j = 9; i < 10; j = i++) if ((pts[i].y > p.y) != (pts[j].y > p.y) && p.x < (pts[j].x - pts[i].x) * (p.y - pts[i].y) / (pts[j].y - pts[i].y) + pts[i].x) inside = !inside;
                float shade = Mathf.Clamp01(0.75f + (p.y - 0.5f) * 0.6f);
                t.SetPixel(x, y, inside ? new Color(1f * shade + 0.1f, 0.82f * shade + 0.05f, 0.2f * shade, 1f) : new Color(0, 0, 0, 0));
            }
            t.Apply(); return t;
        }
        static Texture2D MakeGlow(int n)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float d = Vector2.Distance(new Vector2(x, y) / n, new Vector2(.5f, .5f)) * 2f; t.SetPixel(x, y, new Color(1f, 0.85f, 0.4f, Mathf.Clamp01(1f - d) * Mathf.Clamp01(1f - d))); }
            t.Apply(); return t;
        }

        void Styles()
        {
            if (nameSt != null) return;
            Hud.LoadFonts(); titan = Hud.Display;
            nameSt = new GUIStyle(GUI.skin.label) { fontSize = 44, font = titan, alignment = TextAnchor.UpperLeft };
            descSt = new GUIStyle(GUI.skin.label) { font = Hud.Body, fontSize = 19, wordWrap = true, alignment = TextAnchor.UpperLeft };
            kickSt = new GUIStyle(GUI.skin.label) { fontSize = 20, font = titan, alignment = TextAnchor.UpperLeft };
            cardName = new GUIStyle(nameSt) { fontSize = 34 }; cardDesc = new GUIStyle(descSt) { fontSize = 17 };
        }

        public void Tick(float dt)
        {
            if (cur == null) { if (Achievements.Pending.Count > 0) { cur = Achievements.Pending.Dequeue(); t = 0f; if (AudioBank.I != null) AudioBank.I.Play2D("ach", 0.8f); } return; }
            t += dt; if (t > In + Hold + Out) cur = null;
        }
        public bool Showing { get { return cur != null; } }

        /// <summary>Draw the popup (call from OnGUI after Hud.Begin()).</summary>
        public void DrawToast(Hud hud)
        {
            if (cur == null) return; Styles();
            float w = hud.W, pw = 640f, ph = 128f;
            float k = t < In ? Ease.OutBack(t / In) : (t > In + Hold ? 1f - Ease.InQuad((t - In - Hold) / Out) : 1f);
            float y = Mathf.Lerp(-ph - 20f, 34f, k); float x = (w - pw) / 2f;
            var o = GUI.color; float a = Mathf.Clamp01(k * 1.5f);
            // soft glow behind the panel, dark body, gold frame
            GUI.color = new Color(1f, 0.8f, 0.3f, 0.35f * a); GUI.DrawTexture(new Rect(x - 70, y - 50, pw + 140, ph + 100), glow);
            hud.Rect(new Rect(x - 3, y - 3, pw + 6, ph + 6), new Color(1f, 0.82f, 0.25f, a));
            hud.Rect(new Rect(x, y, pw, ph), new Color(0.05f, 0.06f, 0.1f, 0.96f * a));
            // shine sweeps across once, right after landing
            float sweep = Mathf.Clamp01((t - In * 0.7f) / 0.9f);
            if (sweep > 0f && sweep < 1f) { GUI.BeginGroup(new Rect(x, y, pw, ph)); float sx = Mathf.Lerp(-160f, pw + 60f, sweep); hud.Rect(new Rect(sx, -10, 70, ph + 20), new Color(1f, 1f, 1f, 0.16f)); hud.Rect(new Rect(sx + 70, -10, 24, ph + 20), new Color(1f, 1f, 1f, 0.08f)); GUI.EndGroup(); }
            // star badge: spins in with a pop
            float bs = Mathf.Lerp(0f, 92f, Ease.OutBack((t - 0.1f) / 0.55f)); var bc = new Vector2(x + 72f, y + ph / 2f);
            var m = GUI.matrix; GUIUtility.RotateAroundPivot(Mathf.Lerp(-260f, 0f, Ease.OutCubic((t - 0.1f) / 0.7f)), bc);
            GUI.color = new Color(1, 1, 1, a); GUI.DrawTexture(new Rect(bc.x - bs / 2f, bc.y - bs / 2f, bs, bs), star); GUI.matrix = m;
            // sparkles burst from the badge
            float st = t - 0.55f; if (st > 0f && st < 1.3f)
                for (int i = 0; i < sparkAng.Length; i++) { float d = sparkSpd[i] * Ease.OutCubic(st / 1.3f); float g = 60f * st * st; float sz = sparkSize[i] * (1f - st / 1.3f);
                    GUI.color = new Color(1f, 0.88f, 0.4f, 1f - st / 1.3f); GUI.DrawTexture(new Rect(bc.x + Mathf.Cos(sparkAng[i]) * d - sz / 2f, bc.y + Mathf.Sin(sparkAng[i]) * d + g - sz / 2f, sz, sz), star); }
            GUI.color = o;
            Label(hud, "ACHIEVEMENT UNLOCKED", new Rect(x + 140, y + 16, 480, 22), kickSt, new Color(1f, 0.82f, 0.3f, a));
            Label(hud, cur.Name, new Rect(x + 140, y + 36, 490, 50), nameSt, new Color(1, 1, 1, a));
            Label(hud, cur.Desc, new Rect(x + 140, y + 82, 480, 40), descSt, new Color(0.72f, 0.76f, 0.86f, a));
        }

        static void Label(Hud hud, string s, Rect r, GUIStyle st, Color c) { hud.Shadow(s, r, st, c); }

        /// <summary>The achievements screen: a grid of cards that fade/slide in, gold when earned.</summary>
        public void DrawScreen(Hud hud, System.Action back)
        {
            Styles(); ScreenT += Time.unscaledDeltaTime; float w = hud.W;
            hud.Rect(new Rect(0, 0, w, Hud.H), new Color(0.01f, 0.02f, 0.05f, 0.9f));
            var head = new GUIStyle(nameSt) { fontSize = 64 }; hud.Shadow("Achievements", new Rect(120, 50, 900, 90), head, Color.white);
            hud.Shadow(Achievements.Count + " / " + Achievements.List.Length, new Rect(w - 420, 70, 300, 60), new GUIStyle(nameSt) { fontSize = 44, alignment = TextAnchor.UpperRight }, new Color(1f, 0.82f, 0.25f));
            float bw = 1 - Achievements.Count / (float)Achievements.List.Length; hud.Rect(new Rect(120, 140, w - 240, 10), new Color(1, 1, 1, 0.12f)); hud.Rect(new Rect(120, 140, (w - 240) * (1f - bw), 10), new Color(1f, 0.82f, 0.25f));
            float cw = (w - 240 - 30) / 2f, ch = 100f; int n = 0;
            foreach (var d in Achievements.List)
            {
                int col = n % 2, row = n / 2; float delay = 0.1f + n * 0.04f; float k = Ease.OutCubic((ScreenT - delay) / 0.4f);
                float x = 120 + col * (cw + 30) + (1f - k) * (col == 0 ? -80f : 80f), y = 180 + row * (ch + 12); bool got = Achievements.Has(d.Id);
                var o = GUI.color; GUI.color = new Color(1, 1, 1, k);
                hud.Rect(new Rect(x, y, cw, ch), got ? new Color(1f, 0.82f, 0.25f, 0.12f) : new Color(1, 1, 1, 0.04f));
                hud.Rect(new Rect(x, y, 5, ch), got ? new Color(1f, 0.82f, 0.25f) : new Color(1, 1, 1, 0.15f));
                GUI.color = new Color(got ? 1f : 0.35f, got ? 1f : 0.38f, got ? 1f : 0.45f, k * (got ? 1f : 0.7f)); GUI.DrawTexture(new Rect(x + 22, y + 22, 56, 56), star);
                bool hide = d.Secret && !got;
                hud.Shadow(hide ? "???" : d.Name, new Rect(x + 96, y + 10, cw - 110, 40), cardName, got ? Color.white : new Color(0.8f, 0.82f, 0.9f, 0.85f));
                hud.Shadow(hide ? "A secret." : d.Desc, new Rect(x + 96, y + 50, cw - 110, 46), cardDesc, new Color(0.62f, 0.67f, 0.8f, got ? 1f : 0.8f));
                if (!got && d.Goal > 1) { int p = Achievements.Progress(d.Id); hud.Rect(new Rect(x + 96, y + ch - 16, cw - 130, 6), new Color(1, 1, 1, 0.12f)); hud.Rect(new Rect(x + 96, y + ch - 16, (cw - 130) * Mathf.Clamp01(p / (float)d.Goal), 6), new Color(1f, 0.82f, 0.25f)); }
                GUI.color = o; n++;
            }
            if (hud.Button("Back", Hud.H - 100f, 360f)) back();
        }
    }
}
