using System.Collections.Generic;
using UnityEngine;

namespace Fnaz.Game
{
    /// <summary>Immediate-mode HUD, menus and screen effects. IMGUI needs no packages and scales to any resolution.</summary>
    public sealed class Hud
    {
        public const float H = 1080f;
        Texture2D white, vignette, grain; readonly Texture2D[] grains = new Texture2D[4];
        public static Font Display, Serif, Body;          // Bebas Neue (headings, menu), Cinzel Bold (subtitle), Inter (everything else)
        public static void LoadFonts()
        {
            if (Display != null) return;
            Display = Resources.Load<Font>("Fonts/BebasNeue"); Serif = Resources.Load<Font>("Fonts/Cinzel-Bold"); Body = Resources.Load<Font>("Fonts/Inter-SemiBold");
        }
        GUIStyle big, mid, small, center, btn, title;
        public float Scale = 1f;
        public float Fade, Flash, Static, Dread;   // screen effects 0..1
        public float Letterbox;                     // 0..1: cinematic bars for cutscenes
        public Color FlashColor = Color.white;
        readonly Queue<KeyValuePair<string, float>> subs = new Queue<KeyValuePair<string, float>>();
        string subText = ""; float subLeft;
        public string Toast = ""; float toastLeft;

        public Hud()
        {
            LoadFonts();
            white = new Texture2D(1, 1); white.SetPixel(0, 0, Color.white); white.Apply();
            vignette = MakeVignette(128);
            for (int i = 0; i < grains.Length; i++) grains[i] = MakeGrain(96, 31 + i);
        }

        static Texture2D MakeVignette(int n)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false); t.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float dx = (x / (n - 1f) - 0.5f) * 2f, dy = (y / (n - 1f) - 0.5f) * 2f;
                float d = Mathf.Sqrt(dx * dx + dy * dy); float a = Mathf.SmoothStep(0.35f, 1.35f, d);
                t.SetPixel(x, y, new Color(0, 0, 0, a));
            }
            t.Apply(); return t;
        }
        static Texture2D MakeGrain(int n, int seed)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false); var r = new System.Random(seed); t.wrapMode = TextureWrapMode.Repeat;
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float v = (float)r.NextDouble(); t.SetPixel(x, y, new Color(v, v, v, 0.12f)); }
            t.Apply(); return t;
        }

        void Styles()
        {
            if (big != null) return;
            big = new GUIStyle(GUI.skin.label) { font = Display, fontSize = 104, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
            title = new GUIStyle(big) { fontSize = 64 };
            mid = new GUIStyle(GUI.skin.label) { font = Display, fontSize = 40, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            small = new GUIStyle(GUI.skin.label) { font = Body, fontSize = 23, normal = { textColor = Color.white } };
            center = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter };
            btn = new GUIStyle(GUI.skin.button) { font = Display, fontSize = 38 };
        }

        public void Begin()
        {
            Styles(); Scale = Screen.height / H;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(Scale, Scale, 1f));
        }
        public float W { get { return Screen.width / Scale; } }

        public void Subtitle(string text, float seconds) { if (!string.IsNullOrEmpty(text)) subs.Enqueue(new KeyValuePair<string, float>(text, Mathf.Max(1.6f, seconds))); }
        public void ClearSubs() { subs.Clear(); subLeft = 0; subText = ""; }
        public void ShowToast(string s, float t = 2.5f) { Toast = s; toastLeft = t; }
        public void Tick(float dt)
        {
            Flash = Mathf.Max(0f, Flash - dt * 2.5f); Static = Mathf.Max(0f, Static - dt * 1.5f);
            if (toastLeft > 0f) toastLeft -= dt;
            if (subLeft > 0f) subLeft -= dt; else if (subs.Count > 0) { var s = subs.Dequeue(); subText = s.Key; subLeft = s.Value; } else subText = "";
        }

        // ---- primitives -----------------------------------------------------------------------------
        public void Rect(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, white); GUI.color = o; }
        public void Label(string s, Rect r, GUIStyle st, Color c) { var o = st.normal.textColor; st.normal.textColor = c; GUI.Label(r, s, st); st.normal.textColor = o; }
        public void Shadow(string s, Rect r, GUIStyle st, Color c) { Label(s, new Rect(r.x + 2, r.y + 2, r.width, r.height), st, new Color(0, 0, 0, 0.8f)); Label(s, r, st, c); }
        public bool Button(string s, float y, float w = 520f) { return GUI.Button(new Rect((W - w) / 2f, y, w, 64), s, btn); }

        // ---- overlays --------------------------------------------------------------------------------
        public void Overlays(float fear, float sanityShake)
        {
            float w = W;
            // vignette tightens with fear and low sanity
            var o = GUI.color; GUI.color = new Color(1, 1, 1, Mathf.Clamp01(0.75f + fear * 0.25f + sanityShake * 0.2f)); GUI.DrawTexture(new Rect(0, 0, w, H), vignette); GUI.color = o;
            // film grain, flicker between frames
            var g = grains[(int)(Time.time * 18f) % grains.Length]; float s = 3.2f;
            GUI.DrawTextureWithTexCoords(new Rect(0, 0, w, H), g, new Rect(Random.value, Random.value, w / (g.width * s), H / (g.height * s)));
            if (Static > 0f) { var gs = grains[Random.Range(0, grains.Length)]; GUI.color = new Color(1, 1, 1, Static * 5f); GUI.DrawTextureWithTexCoords(new Rect(0, 0, w, H), gs, new Rect(Random.value, Random.value, w / (gs.width * 1.5f), H / (gs.height * 1.5f))); GUI.color = o; }
            if (sanityShake > 0.2f) Rect(new Rect(0, 0, w, H), new Color(0.5f, 0f, 0f, (sanityShake - 0.2f) * 0.25f));
            if (Flash > 0f) Rect(new Rect(0, 0, w, H), new Color(FlashColor.r, FlashColor.g, FlashColor.b, Flash));
            if (Fade > 0f) Rect(new Rect(0, 0, w, H), new Color(0, 0, 0, Fade));
            if (Letterbox > 0.001f) { float bh = 118f * Letterbox; Rect(new Rect(0, 0, w, bh), Color.black); Rect(new Rect(0, H - bh, w, bh), Color.black); }
        }

        public void Crosshair(bool active)
        {
            float w = W; float s = active ? 10f : 5f;
            Rect(new Rect(w / 2f - s / 2f, H / 2f - s / 2f, s, s), new Color(1, 1, 1, active ? 0.9f : 0.35f));
        }

        public void Prompt(string text, float hold01 = -1f)
        {
            float w = W;
            Shadow("[E]  " + text, new Rect(w / 2f - 400, H / 2f + 60, 800, 40), center, Color.white);
            if (hold01 >= 0f) { Rect(new Rect(w / 2f - 120, H / 2f + 105, 240, 10), new Color(0, 0, 0, 0.7f)); Rect(new Rect(w / 2f - 118, H / 2f + 107, 236f * hold01, 6), new Color(0.9f, 0.9f, 0.9f, 0.95f)); }
        }

        public void Bars(float stamina01, float battery01, int batteries, int glasses, string clock, string night, float power01, bool showPower, float sanity01, bool showSanity)
        {
            float w = W;
            Shadow(clock, new Rect(w - 360, 24, 330, 70), new GUIStyle(big) { fontSize = 56, alignment = TextAnchor.MiddleRight }, new Color(0.95f, 0.95f, 0.9f));
            Shadow(night, new Rect(w - 360, 86, 330, 34), new GUIStyle(small) { alignment = TextAnchor.MiddleRight }, new Color(0.8f, 0.8f, 0.8f));
            // stamina centre-bottom
            float bw = 360; Rect(new Rect(w / 2f - bw / 2f, H - 64, bw, 10), new Color(0, 0, 0, 0.55f));
            Rect(new Rect(w / 2f - bw / 2f + 1, H - 63, (bw - 2) * stamina01, 8), Color.Lerp(new Color(0.9f, 0.2f, 0.1f), new Color(0.85f, 0.85f, 0.8f), stamina01));
            // flashlight battery + inventory bottom-left
            Shadow("FLASHLIGHT", new Rect(32, H - 130, 300, 28), small, new Color(0.8f, 0.8f, 0.8f));
            Rect(new Rect(32, H - 98, 220, 16), new Color(0, 0, 0, 0.6f)); Rect(new Rect(34, H - 96, 216f * battery01, 12), battery01 > 0.25f ? new Color(0.95f, 0.85f, 0.4f) : new Color(0.9f, 0.2f, 0.1f));
            Shadow("Batteries " + batteries + "  [R]   Glass " + glasses + "  [G]", new Rect(32, H - 74, 480, 28), small, new Color(0.9f, 0.9f, 0.9f));
            if (showPower) Shadow("POWER " + Mathf.CeilToInt(power01 * 100f) + "%", new Rect(w - 360, 124, 330, 30), new GUIStyle(small) { alignment = TextAnchor.MiddleRight }, power01 > 0.25f ? new Color(0.7f, 1f, 0.7f) : new Color(1f, 0.4f, 0.3f));
            if (showSanity) Shadow("SANITY " + Mathf.CeilToInt(sanity01 * 100f) + "%", new Rect(w - 360, 156, 330, 30), new GUIStyle(small) { alignment = TextAnchor.MiddleRight }, Color.Lerp(new Color(1f, 0.3f, 0.3f), new Color(0.9f, 0.9f, 1f), sanity01));
        }

        public void Objective(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            Shadow(text, new Rect(32, 28, 900, 34), small, new Color(1f, 0.95f, 0.7f));
        }

        public void Subtitles()
        {
            float w = W;
            if (subLeft > 0f && subText.Length > 0) { Rect(new Rect(w / 2f - 620, H - 220, 1240, 74), new Color(0, 0, 0, 0.55f)); Label(subText, new Rect(w / 2f - 600, H - 220, 1200, 74), new GUIStyle(center) { wordWrap = true, fontSize = 26 }, Color.white); }
            if (toastLeft > 0f) Shadow(Toast, new Rect(w / 2f - 500, 160, 1000, 40), center, new Color(1f, 0.9f, 0.6f, Mathf.Clamp01(toastLeft)));
        }

        // ---- full screens ----------------------------------------------------------------------------
        public void Card(string top, string bottom, float alpha = 1f)
        {
            float w = W; Rect(new Rect(0, 0, w, H), new Color(0, 0, 0, alpha));
            Label(top, new Rect(0, H / 2f - 120, w, 140), big, new Color(1, 1, 1, alpha)); if (!string.IsNullOrEmpty(bottom)) Label(bottom, new Rect(0, H / 2f + 40, w, 60), mid, new Color(0.8f, 0.8f, 0.8f, alpha));
        }

        // ---- title screen: stacked wordmark in Bebas Neue, Cinzel subtitle, a quiet two-column menu, blue CRT grade ----
        public float MenuT;                       // seconds since the menu opened (drives the slide-in)
        Texture2D shade, lineTex; GUIStyle menuBtn, tag;

        void MenuStyles()
        {
            if (menuBtn != null) return;
            shade = new Texture2D(64, 1, TextureFormat.RGBA32, false); shade.wrapMode = TextureWrapMode.Clamp;
            for (int x = 0; x < 64; x++) shade.SetPixel(x, 0, new Color(0.008f, 0.016f, 0.04f, Mathf.SmoothStep(0.95f, 0f, x / 63f)));
            shade.Apply();
            lineTex = new Texture2D(1, 5, TextureFormat.RGBA32, false); lineTex.wrapMode = TextureWrapMode.Repeat; lineTex.filterMode = FilterMode.Point;
            for (int y = 0; y < 5; y++) lineTex.SetPixel(0, y, y < 2 ? new Color(0, 0, 0, 0.30f) : new Color(0, 0, 0, 0f));
            lineTex.Apply();
            var clear = new Texture2D(1, 1); clear.SetPixel(0, 0, new Color(0, 0, 0, 0)); clear.Apply();
            menuBtn = new GUIStyle(GUI.skin.button) { fontSize = 44, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(44, 10, 0, 0), font = Display };
            menuBtn.normal.background = clear; menuBtn.hover.background = clear; menuBtn.active.background = clear; menuBtn.focused.background = clear;
            menuBtn.normal.textColor = new Color(0.78f, 0.81f, 0.88f); menuBtn.hover.textColor = Color.white; menuBtn.active.textColor = new Color(0.75f, 0.8f, 1f);
            tag = new GUIStyle(GUI.skin.label) { fontSize = 20, font = Body, normal = { textColor = new Color(0.48f, 0.53f, 0.65f) } };
        }

        bool MenuButton(string label, float x, float y, float delay)
        {
            float k = Ease.OutCubic((MenuT - delay) / 0.45f); var r = new Rect(x - (1f - k) * 120f, y, 400, 58);
            var o = GUI.color; GUI.color = new Color(1, 1, 1, k);
            bool hot = r.Contains(Event.current.mousePosition);
            if (hot) { Rect(new Rect(r.x + 6, r.y + 12, 4, 34), new Color(0.95f, 0.18f, 0.22f, 0.95f)); Rect(new Rect(r.x + 6, r.y + 55, 250, 1), new Color(1f, 1f, 1f, 0.18f)); }
            bool clicked = GUI.Button(r, label, menuBtn); GUI.color = o; return clicked && k > 0.9f;
        }

        public void Menu(System.Action<string> onPick, bool canContinue, int continueNight, bool customUnlocked)
        {
            MenuStyles(); float w = W, t = Time.unscaledTime; MenuT += Time.unscaledDeltaTime;
            Rect(new Rect(0, 0, w, H), new Color(0.11f, 0.23f, 0.59f, 0.22f));
            GUI.DrawTexture(new Rect(0, 0, w * 0.55f, H), shade, ScaleMode.StretchToFill);
            float flick = Mathf.PerlinNoise(t * 2.2f, 7f) > 0.93f ? 0.7f : 1f;
            var l1 = new GUIStyle(big) { fontSize = 120, alignment = TextAnchor.UpperLeft, font = Display }; var l2 = new GUIStyle(l1) { fontSize = 54 }; var l3 = new GUIStyle(l1) { fontSize = 188 };
            Wordmark("FIVE NIGHTS", 148, 78, l1, flick); Wordmark("AT", 152, 188, l2, flick); Wordmark("ZAYED'S", 146, 226, l3, flick);
            var rev = new GUIStyle(big) { font = Serif, fontSize = 40, alignment = TextAnchor.UpperLeft };
            Rect(new Rect(152, 430, 140f * Ease.OutCubic(MenuT / 1.2f), 3), new Color(0.9f, 0.14f, 0.2f, 0.95f));
            Label("SHABUBU'S REVENGE", new Rect(153, 447, 1100, 60), rev, new Color(0.2f, 0f, 0.03f));
            Label("SHABUBU'S REVENGE", new Rect(151, 445, 1100, 60), rev, new Color(0.92f, 0.16f, 0.22f, 0.9f + 0.1f * Mathf.Sin(t * 2.4f)));
            float x1 = 150f, x2 = 540f, y = 575f, d = 0.4f; int n = 0;
            string[] ids = { canContinue ? "continue" : null, customUnlocked ? "custom" : null, "new", "achievements", "controls", "quit" };
            string[] lbl = { "CONTINUE  -  NIGHT " + continueNight, "CUSTOM NIGHT", "NEW GAME", "ACHIEVEMENTS", "CONTROLS", "QUIT" };
            for (int i = 0; i < ids.Length; i++)
            {
                if (ids[i] == null) continue;
                float x = n % 2 == 0 ? x1 : x2; float yy = y + (n / 2) * 66f;
                if (MenuButton(lbl[i], x, yy, d + n * 0.045f)) onPick(ids[i]); n++;
            }
            Label("PROTOTYPE BUILD", new Rect(w - 360, H - 62, 330, 30), new GUIStyle(tag) { alignment = TextAnchor.MiddleRight }, new Color(0.48f, 0.53f, 0.65f));
            GUI.DrawTextureWithTexCoords(new Rect(0, 0, w, H), lineTex, new Rect(0, 0, 1, H / 5f));
        }

        void Wordmark(string text, float x, float y, GUIStyle st, float a)
        {
            for (int i = 0; i < 6; i++) { float ang = i * Mathf.PI / 3f; Label(text, new Rect(x + Mathf.Cos(ang) * 5f, y + Mathf.Sin(ang) * 5f, 1400, 240), st, new Color(0.67f, 0.75f, 1f, 0.06f * a)); }
            Label(text, new Rect(x + 3, y + 3, 1400, 240), st, new Color(0, 0, 0, 0.9f)); Label(text, new Rect(x, y, 1400, 240), st, new Color(0.96f, 0.97f, 1f, a));
        }

        public void Controls(System.Action back)
        {
            float w = W; Rect(new Rect(0, 0, w, H), new Color(0, 0, 0, 0.85f));
            string t = "WASD  move        Shift  sprint (stamina)        Ctrl / C  crouch (hide under tables)\nMouse  look        F  flashlight        R  swap battery        G  throw glass (distracts)\nE  interact (hold for generator, reset)        Tab  pause\n\nClose each stage curtain with E, and tighten it again when it starts to bulge.\nThe office door and monitor are your safe spot, but camping calls the Cat.\nNight 5: boot the generator, then keep the power alive.";
            Label("CONTROLS", new Rect(0, 90, w, 90), big, Color.white);
            Label(t, new Rect(w / 2f - 760, 240, 1520, 520), new GUIStyle(mid) { alignment = TextAnchor.UpperCenter, wordWrap = true, fontSize = 30 }, new Color(0.9f, 0.9f, 0.9f));
            if (Button("Back", 860)) back();
        }

        public void Custom(int[] lv, System.Action play, System.Action back)
        {
            float w = W; Rect(new Rect(0, 0, w, H), new Color(0, 0, 0, 0.85f));
            Label("CUSTOM NIGHT", new Rect(0, 80, w, 100), big, Color.white);
            string[] names = { "Zayed the Camel", "Bubbles the Cat", "Taffy the Goat", "Sherbet the Falcon" };
            for (int i = 0; i < 4; i++)
            {
                float y = 260 + i * 120; Label(names[i], new Rect(w / 2f - 500, y, 500, 50), mid, Color.white);
                if (GUI.Button(new Rect(w / 2f + 20, y, 60, 56), "-", btn)) lv[i] = Mathf.Max(0, lv[i] - 1);
                Label(lv[i].ToString(), new Rect(w / 2f + 90, y, 120, 56), mid, new Color(1f, 0.85f, 0.4f));
                if (GUI.Button(new Rect(w / 2f + 220, y, 60, 56), "+", btn)) lv[i] = Mathf.Min(20, lv[i] + 1);
            }
            if (Button("Start", 820)) play(); if (Button("Back", 900)) back();
        }

        public void Pause(System.Action resume, System.Action menu)
        {
            float w = W; Rect(new Rect(0, 0, w, H), new Color(0, 0, 0, 0.7f)); Label("PAUSED", new Rect(0, 200, w, 120), big, Color.white);
            if (Button("Resume", 450)) resume(); if (Button("Main Menu", 540)) menu();
        }

        public void GameOver(string by, System.Action retry, System.Action menu)
        {
            float w = W; Rect(new Rect(0, 0, w, H), new Color(0, 0, 0, 0.8f)); Label("YOU DIDN'T MAKE IT", new Rect(0, 200, w, 120), big, new Color(0.9f, 0.15f, 0.15f));
            Label(by, new Rect(0, 330, w, 60), mid, new Color(0.8f, 0.8f, 0.8f));
            if (Button("Try Again", 500)) retry(); if (Button("Main Menu", 590)) menu();
        }

        public void MonitorFrame(Texture feed, string camName, string[] names, int index, System.Action<int> pick, float power01, string clock)
        {
            float w = W; Rect(new Rect(0, 0, w, H), Color.black);
            if (feed != null) GUI.DrawTexture(new Rect(w / 2f - 640, 90, 1280, 720), feed, ScaleMode.StretchToFill);
            Rect(new Rect(w / 2f - 640, 90, 1280, 720), new Color(0.1f, 0.4f, 0.2f, 0.18f));
            Shadow("CAM  " + camName + "      " + clock + "      POWER " + Mathf.CeilToInt(power01 * 100f) + "%", new Rect(w / 2f - 640, 100, 1280, 40), small, new Color(0.7f, 1f, 0.8f));
            for (int i = 0; i < names.Length; i++)
            {
                var r = new Rect(w / 2f - 640 + i * 183f, 830, 175, 56);
                var old = GUI.color; GUI.color = i == index ? new Color(0.6f, 1f, 0.7f) : Color.white;
                if (GUI.Button(r, names[i], new GUIStyle(btn) { fontSize = 22 })) pick(i); GUI.color = old;
            }
            Shadow("[E] / Esc: put the monitor down", new Rect(w / 2f - 400, 905, 800, 40), center, new Color(0.7f, 0.9f, 0.8f));
        }
    }
}
