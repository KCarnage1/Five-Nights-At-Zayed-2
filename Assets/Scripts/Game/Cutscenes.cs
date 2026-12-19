using System.Collections.Generic;
using UnityEngine;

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
        static readonly Vector3 Desk = new Vector3(0, 1.6f, -1.5f), Stage = new Vector3(0, 2.2f, 14.5f), Door = new Vector3(0, 1.4f, -9f);
        public static float Total(List<Shot> s) { float t = 0; foreach (var x in s) t += x.Dur; return t; }

        public static List<Shot> ForNight(int night)
        {
            var L = new List<Shot>();
            switch (Mathf.Clamp(night, 1, 5))
            {
                case 1: // the order nobody delivered
                    L.Add(new Shot(3.2f, new Vector3(0, 1.8f, -9.5f), new Vector3(0, 1.75f, -7.5f), new Vector3(0, 1.3f, -6f), new Vector3(0, 1.4f, 0)).Lens(58, 64).Snd("chime").Say("Abdulla's Cafeteria closed years ago. The phone line moved to Salem's Candy."));
                    L.Add(new Shot(3.4f, new Vector3(3.5f, 1.2f, 3f), new Vector3(1.4f, 1.3f, 5.5f), new Vector3(0, 1.5f, 13f), new Vector3(0, 2.2f, 14.5f)).Lens(54, 46).Say("One order was written down that week. Nobody carried it to the kitchen.", 0.2f));
                    L.Add(new Shot(3.0f, Desk + new Vector3(0, .1f, -1.5f), Desk + new Vector3(0, 0, -0.2f), new Vector3(0, 1.0f, 0), new Vector3(0, 1.3f, 8f)).Lens(70, 62).Say("You are Rashid. Six hours until the police arrive. Keep the curtains closed.", 0.2f));
                    break;
                case 2: // Qerh and the file
                    L.Add(new Shot(3.2f, new Vector3(-4.2f, 1.1f, -3f), new Vector3(-3.4f, 1.15f, -1.2f), new Vector3(-3f, 1.2f, 0f), new Vector3(0, 1.4f, 6f)).Lens(60, 52).Snd("static", 0.1f).Say("Qerh Cooperations handled the cafeteria's file. They read your report. They reopened it."));
                    L.Add(new Shot(3.2f, new Vector3(2.6f, 3.2f, 6f), new Vector3(-2.6f, 3.0f, 6f), new Vector3(0, 2.0f, 14.5f), new Vector3(0, 2.2f, 14.5f)).Lens(50, 50).Say("The Zayeds only wait where there is someone to wait for.", 0.3f));
                    L.Add(new Shot(2.6f, Desk + new Vector3(0, .05f, -1.2f), Desk, new Vector3(0, 1.4f, 7f), new Vector3(0, 1.2f, 3f)).Say("Find the generator first. Nothing moves until the power is on.", 0.2f));
                    break;
                case 3: // four friends, one party
                    L.Add(new Shot(3.4f, new Vector3(-2.2f, 1.0f, 8.0f), new Vector3(2.2f, 1.05f, 8.0f), new Vector3(0, 1.3f, 14f), new Vector3(0, 1.4f, 14f)).Lens(52, 52).Say("It was a costume party. A camel, a cat, a goat and a falcon.", 0.2f));
                    L.Add(new Shot(3.2f, new Vector3(0.5f, 1.4f, 11f), new Vector3(0.2f, 1.5f, 8.5f), new Vector3(0, 2.0f, 14.5f), new Vector3(0, 2.1f, 14.5f)).Lens(48, 40).Say("They waited by the window until the lights went out. Then they went home.", 0.2f));
                    L.Add(new Shot(2.8f, Desk + new Vector3(0, .1f, -1.2f), Desk, new Vector3(1.5f, 1.4f, 5f), new Vector3(-1.5f, 1.4f, 5f)).Say("A promise that nobody is left to keep does not end.", 0.2f));
                    break;
                case 4: // the soul split
                    L.Add(new Shot(3.2f, new Vector3(0, 0.4f, 5f), new Vector3(0, 0.7f, 8f), new Vector3(0, 2.5f, 14.5f), new Vector3(0, 2.6f, 14.5f)).Lens(70, 58).Rattle(0.01f).Say("It did not fit in one body, so it split into four."));
                    L.Add(new Shot(3.0f, new Vector3(-3f, 1.6f, 9f), new Vector3(-1.5f, 1.65f, 10f), new Vector3(-0.8f, 2.2f, 14.5f), new Vector3(0.8f, 2.2f, 14.5f)).Lens(50, 44).Say("Patience. Nerve. Memory. Hunger.", 0.2f));
                    L.Add(new Shot(2.6f, Desk + new Vector3(0, .1f, -1.2f), Desk, new Vector3(0, 1.2f, 6f), new Vector3(0, 1.3f, 9f)).Say("Tonight, one of them is already inside the hall.", 0.2f));
                    break;
                default: // the delivery
                    L.Add(new Shot(3.4f, Door, Door + new Vector3(0, 0.05f, 3.5f), new Vector3(0, 1.4f, 0), new Vector3(0, 1.4f, 8f)).Lens(60, 54).Snd("static", 0.1f).Say("The line is open one last time. Twelve cupcakes. Four candles each. By six."));
                    L.Add(new Shot(3.2f, new Vector3(1.2f, 1.7f, 0f), new Vector3(0.4f, 1.62f, -0.4f), new Vector3(0, 2.2f, 14.5f), new Vector3(0, 1.0f, 0)).Lens(56, 66).Rattle(0.006f).Say("You wrote the order down, Rashid. Now it comes to be delivered.", 0.2f));
                    L.Add(new Shot(2.4f, Desk + new Vector3(0, .1f, -1.0f), Desk, new Vector3(0, 1.3f, 5f), new Vector3(0, 1.3f, 5f)).Say("Boot the power. Then run. Do not look into his eyes.", 0.2f));
                    break;
            }
            return L;
        }

        /// <summary>Evaluates the shot list at time t: sets the camera and fires captions/sounds once. Returns the eased camera state.</summary>
        public static void Evaluate(List<Shot> shots, float t, Camera cam, HashSet<int> fired, System.Action<string, float> caption, System.Action<string> sfx, System.Action<string> voice)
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
                return;
            }
        }
    }
}
