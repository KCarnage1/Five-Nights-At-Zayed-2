using System.Collections.Generic;
using UnityEngine;
using V3 = UnityEngine.Vector3;

namespace Fnaz.Game
{
    /// <summary>One camera shot: position and look-target keyframes eased between two points, a lens change, optional caption/sound/shake.
    /// Cutscene rules used here (from the cutscene-design research in docs/CUTSCENES.md): short, skippable, the camera acts (slow push or drift, never static),
    /// every cut changes the angle by more than 30 degrees, and control returns to the player in the pose the scene ended on.</summary>
    public sealed class Shot
    {
        public float Dur; public Vector3 PosA, PosB, LookA, LookB; public float FovA = 62f, FovB = 62f, Shake;
        public string Caption, Sfx, Voice; public float CapAt, SfxAt;
        public Shot(float dur, Vector3 posA, Vector3 posB, Vector3 lookA, Vector3 lookB) { Dur = dur; PosA = posA; PosB = posB; LookA = lookA; LookB = lookB; }
        public Shot Lens(float a, float b) { FovA = a; FovB = b; return this; }
        public Shot Say(string c, float at = 0.3f) { Caption = c; CapAt = at; return this; }
        public Shot Snd(string s, float at = 0f) { Sfx = s; SfxAt = at; return this; }
        public Shot Vox(string clip) { Voice = clip; return this; }
        public Shot Rattle(float a) { Shake = a; return this; }
    }

    /// <summary>The story told before each night (FNAZ 1 lore: Rashid, the lost order, Qerh Cooperations, the Zayeds as one soul in four bodies).</summary>
    public static class Cutscenes
    {
        // Real map positions (DinerMap / Diner.cs): office desk z=-7.5 (player starts at z=-6.2), entry (0,1.5), dining rooms z=7,
        // stage z=14 with Zayed at x=-9, Bubbles at x=0, Taffy at x=9, generator room (19,-6), exit door (-9,-1.4).
        static V3 P(float x, float y, float z) { return new V3(x, y, z); }
        public static float Total(List<Shot> s) { float t = 0; foreach (var x in s) t += x.Dur; return t; }
        /// <summary>A caption needs time to be read: about 16 characters a second plus a beat before and after.</summary>
        static Shot Timed(Shot s) { if (s.Caption != null) s.Dur = Mathf.Max(s.Dur, s.CapAt + s.Caption.Length / 16f + 0.7f); return s; }

        public static List<Shot> ForNight(int night)
        {
            var L = new List<Shot>();
            switch (Mathf.Clamp(night, 1, 5))
            {
                case 1: // the order nobody delivered
                    L.Add(Timed(new Shot(3.0f, P(0, 2.7f, -3.0f), P(0, 2.3f, 2.5f), P(0, 2.4f, 14), P(0, 2.5f, 14)).Lens(58, 50).Snd("chime").Say("Abdulla's Cafeteria closed years ago. Its phone line moved to Salem's Candy.")));
                    L.Add(Timed(new Shot(3.0f, P(-4.5f, 1.5f, 7.5f), P(-6.2f, 1.7f, 10.5f), P(-9, 2.6f, 14), P(-9, 2.7f, 14)).Lens(54, 44).Say("One order was written down that week. Nobody carried it to the kitchen.", 0.2f)));
                    L.Add(Timed(new Shot(2.8f, P(0.6f, 1.85f, -3.6f), P(0, 1.62f, -6.0f), P(0, 1.2f, -7.5f), P(0, 1.55f, 8f)).Lens(66, 72).Say("You are Rashid. Six hours until the police arrive.", 0.2f)));
                    break;
                case 2: // Qerh and the file
                    L.Add(Timed(new Shot(3.0f, P(0.2f, 1.35f, -5.8f), P(0.8f, 1.05f, -6.7f), P(1.3f, 0.75f, -7.5f), P(1.3f, 0.7f, -7.5f)).Lens(52, 40).Snd("static", 0.1f).Say("Qerh Cooperations handled the cafeteria's file. They read your report, and reopened it.")));
                    L.Add(Timed(new Shot(3.0f, P(13.5f, 2.0f, -3.5f), P(16.0f, 1.8f, -4.8f), P(19, 1.3f, -6), P(19, 1.4f, -6)).Lens(56, 46).Say("Nothing moves in this building until someone boots the generator.", 0.2f)));
                    L.Add(Timed(new Shot(2.8f, P(0, 1.7f, -4.4f), P(0, 1.62f, -6.0f), P(0, 1.5f, 6f), P(0, 1.5f, 9f)).Say("The Zayeds only wait where there is someone to wait for.", 0.2f)));
                    break;
                case 3: // four friends, one party
                    L.Add(Timed(new Shot(3.2f, P(-3.0f, 1.3f, 3.2f), P(3.0f, 1.35f, 3.4f), P(0, 1.1f, 7), P(0, 1.1f, 7)).Lens(52, 52).Say("It was a costume party. A camel, a cat, a goat and a falcon.", 0.2f)));
                    L.Add(Timed(new Shot(3.2f, P(0.3f, 2.2f, 8.6f), P(0.1f, 2.45f, 10.6f), P(0, 2.7f, 14), P(0, 2.8f, 14)).Lens(48, 38).Say("They waited by the window until the lights went out. Then they went home.", 0.2f)));
                    L.Add(Timed(new Shot(2.8f, P(0, 1.75f, -4.6f), P(0, 1.62f, -6.0f), P(2.5f, 1.4f, 4f), P(-2.5f, 1.4f, 4f)).Say("A promise nobody is left to keep does not end.", 0.2f)));
                    break;
                case 4: // the soul split
                    L.Add(Timed(new Shot(3.2f, P(7.0f, 0.5f, 8.5f), P(7.8f, 0.9f, 10.8f), P(9, 2.8f, 14), P(9, 2.9f, 14)).Lens(68, 56).Rattle(0.008f).Say("It did not fit in one body, so it split into four.")));
                    L.Add(Timed(new Shot(3.4f, P(-3.5f, 1.8f, 9.5f), P(3.5f, 1.8f, 10.0f), P(-6, 2.7f, 14), P(6, 2.7f, 14)).Lens(50, 44).Say("Patience. Nerve. Memory. Hunger.", 0.2f)));
                    L.Add(Timed(new Shot(2.8f, P(0, 1.75f, -4.6f), P(0, 1.62f, -6.0f), P(0, 1.3f, 5f), P(0, 1.3f, 9f)).Say("Tonight, one of them is already in the hall.", 0.2f)));
                    break;
                default: // the delivery
                    L.Add(Timed(new Shot(3.2f, P(-5.8f, 1.7f, -4.8f), P(-7.0f, 1.6f, -2.8f), P(-9, 1.4f, -1.4f), P(-9, 1.4f, -1.4f)).Lens(60, 50).Snd("static", 0.1f).Say("The line opens one last time. Twelve cupcakes, four candles each, by six.")));
                    L.Add(Timed(new Shot(3.2f, P(0.8f, 1.7f, -5.2f), P(0.2f, 1.6f, -6.0f), P(0, 2.4f, 14), P(0, 1.2f, -7.5f)).Lens(56, 66).Rattle(0.006f).Say("You wrote the order down, Rashid. Now it comes to be delivered.", 0.2f)));
                    L.Add(Timed(new Shot(2.6f, P(0, 1.7f, -4.8f), P(0, 1.62f, -6.0f), P(0, 1.3f, 5f), P(0, 1.3f, 5f)).Say("Boot the power. Then run. Do not look into his eyes.", 0.2f)));
                    break;
            }
            return L;
        }

        /// <summary>Evaluates the shot list at time t: sets the camera and fires captions/sounds once. Returns the eased camera state.</summary>
        public static float Evaluate(List<Shot> shots, float t, Camera cam, HashSet<int> fired, System.Action<string, float> caption, System.Action<string> sfx, System.Action<string> voice)
        {
            float start = 0f;
            for (int i = 0; i < shots.Count; i++)
            {
                var s = shots[i]; if (t > start + s.Dur && i < shots.Count - 1) { start += s.Dur; continue; }
                float lt = Mathf.Clamp(t - start, 0f, s.Dur), u = Ease.InOutSine(lt / s.Dur);
                Vector3 p = Vector3.Lerp(s.PosA, s.PosB, u), look = Vector3.Lerp(s.LookA, s.LookB, u);
                if (s.Shake > 0f) p += new Vector3(Mathf.Sin(t * 29f), Mathf.Cos(t * 23f), 0f) * s.Shake;
                p += new Vector3(Mathf.Sin(t * 0.7f) * 0.04f, Mathf.Sin(t * 1.1f) * 0.02f, 0f);        // handheld drift: the camera is never dead still
                cam.transform.position = p; cam.transform.rotation = Quaternion.LookRotation(look - p); cam.fieldOfView = Mathf.Lerp(s.FovA, s.FovB, u);
                if (s.Caption != null && lt >= s.CapAt && fired.Add(i * 3)) caption(s.Caption, Mathf.Max(1.8f, s.Dur - s.CapAt));
                if (s.Sfx != null && lt >= s.SfxAt && fired.Add(i * 3 + 1)) sfx(s.Sfx);
                if (s.Voice != null && fired.Add(i * 3 + 2)) voice(s.Voice);
                float edge = Mathf.Min(lt, s.Dur - lt), dip = (i > 0 && lt < 0.18f ? 1f - lt / 0.18f : 0f) + (i < shots.Count - 1 && s.Dur - lt < 0.18f ? 1f - (s.Dur - lt) / 0.18f : 0f);
                return Mathf.Clamp01(dip) * 0.85f;
            }
            return 0f;
        }
    }
}
