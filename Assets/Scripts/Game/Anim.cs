using System;
using UnityEngine;

namespace Fnaz.Game
{
    /// <summary>Easing curves and a critically-damped spring: the building blocks of every animation in the game.</summary>
    public static class Ease
    {
        public static float OutCubic(float t) { t = Mathf.Clamp01(t); float u = 1f - t; return 1f - u * u * u; }
        public static float InOutSine(float t) { return 0.5f - 0.5f * Mathf.Cos(Mathf.Clamp01(t) * Mathf.PI); }
        public static float OutBack(float t) { t = Mathf.Clamp01(t); const float c = 1.70158f; float u = t - 1f; return 1f + (c + 1f) * u * u * u + c * u * u; }
        public static float InQuad(float t) { t = Mathf.Clamp01(t); return t * t; }
        public static float Pulse(float t, float a, float b) { return Mathf.Clamp01(Mathf.InverseLerp(a, (a + b) * 0.5f, t)) * Mathf.Clamp01(Mathf.InverseLerp(b, (a + b) * 0.5f, t)); }
    }

    /// <summary>Critically damped spring (no overshoot at damping 1). Smooths anything: poses, FOV, light intensity.</summary>
    public struct Spring
    {
        public float Value, Velocity;
        public Spring(float v) { Value = v; Velocity = 0f; }
        public float Step(float target, float frequency, float damping, float dt)
        {
            float w = 2f * Mathf.PI * Mathf.Max(0.01f, frequency);
            // semi-implicit Euler, stable for dt up to ~1/(2*freq)
            int steps = Mathf.Max(1, Mathf.CeilToInt(dt * w * 0.5f));
            float h = dt / steps;
            for (int i = 0; i < steps; i++)
            {
                Velocity += (w * w * (target - Value) - 2f * damping * w * Velocity) * h;
                Value += Velocity * h;
            }
            return Value;
        }
        public void Snap(float v) { Value = v; Velocity = 0f; }
    }

    /// <summary>What a character is doing. The rig blends smoothly between these.</summary>
    public enum Mood { Idle, Stage, Walk, Run, Stalk, Search, Lunge, Scare, Frozen, Hunt, Perform, Pound, Reach, Stagger }

    /// <summary>Target pose parameters for one mood. Every field is spring-smoothed by the rig.</summary>
    public struct PoseParams
    {
        public float Stride;     // walk-cycle speed (radians/sec)
        public float Swing;      // leg swing amplitude (deg)
        public float Knee;       // knee bend (deg)
        public float ArmSwing;   // arm swing (deg)
        public float Elbow;      // elbow bend (deg)
        public float ArmRaise;   // arms lifted sideways/up (deg)
        public float Lean;       // forward lean of spine (deg)
        public float Bob;        // hip bob (metres)
        public float Crouch;     // hips lowered (metres)
        public float HeadShake;  // random head jitter (deg)
        public float Sway;       // side-to-side body sway (deg)
        public float Jaw;        // beak/jaw opening 0..1
        public float Twitch;     // arm/finger twitch amplitude (deg)

        public static PoseParams For(Mood m)
        {
            var p = new PoseParams();
            switch (m)
            {
                case Mood.Idle:   p.Swing = 0; p.Elbow = 8; p.Sway = 1.2f; p.Twitch = 1f; break;
                case Mood.Stage:  p.Elbow = 14; p.Sway = 2.5f; p.HeadShake = 0.4f; p.ArmRaise = 6; break;
                case Mood.Walk:   p.Stride = 6.5f; p.Swing = 26; p.Knee = 28; p.ArmSwing = 22; p.Elbow = 14; p.Lean = 4; p.Bob = 0.035f; p.Sway = 1.5f; break;
                case Mood.Stalk:  p.Stride = 4.2f; p.Swing = 20; p.Knee = 42; p.ArmSwing = 8; p.Elbow = 45; p.ArmRaise = 18; p.Lean = 14; p.Crouch = 0.12f; p.Bob = 0.02f; p.HeadShake = 1.2f; p.Twitch = 4f; break;
                case Mood.Run:    p.Stride = 13f; p.Swing = 52; p.Knee = 70; p.ArmSwing = 50; p.Elbow = 75; p.Lean = 22; p.Bob = 0.07f; p.Sway = 3f; p.HeadShake = 1f; break;
                case Mood.Hunt:   p.Stride = 15f; p.Swing = 60; p.Knee = 80; p.ArmSwing = 30; p.Elbow = 40; p.ArmRaise = 55; p.Lean = 26; p.Bob = 0.08f; p.Sway = 4f; p.HeadShake = 2f; p.Jaw = 0.8f; p.Twitch = 8f; break;
                case Mood.Search: p.Stride = 3f; p.Swing = 10; p.Knee = 14; p.ArmSwing = 6; p.Elbow = 30; p.Lean = 8; p.HeadShake = 6f; p.Sway = 3f; break;
                case Mood.Lunge:  p.Swing = 8; p.Knee = 30; p.Elbow = 20; p.ArmRaise = 110; p.Lean = 30; p.Jaw = 1f; p.HeadShake = 4f; p.Twitch = 14f; break;
                case Mood.Scare:  p.Swing = 0; p.Knee = 12; p.Elbow = 10; p.ArmRaise = 150; p.Lean = 36; p.Jaw = 1f; p.HeadShake = 9f; p.Twitch = 20f; p.Bob = 0.02f; break;
                case Mood.Perform: p.Elbow = 40; p.ArmRaise = 30; p.Sway = 5f; p.Bob = 0.025f; p.Stride = 4.5f; p.Jaw = 0.5f; p.HeadShake = 0.6f; break;   // stage show: arms pump, head bobs, mouth works
                case Mood.Pound:   p.Elbow = 60; p.ArmRaise = 20; p.Lean = 16; p.HeadShake = 3f; p.Twitch = 6f; p.Jaw = 0.7f; break;                       // beating on a door
                case Mood.Reach:   p.Elbow = 12; p.Lean = 24; p.Knee = 10; p.Twitch = 3f; p.HeadShake = 1.5f; p.Crouch = 0.05f; break;                    // one arm stretched forward
                case Mood.Stagger: p.Stride = 2.2f; p.Swing = 14; p.Knee = 24; p.ArmSwing = 18; p.Elbow = 30; p.Lean = 12; p.Sway = 9f; p.Bob = 0.03f; p.HeadShake = 5f; p.Twitch = 8f; break; // drunk lurch after a stun
                case Mood.Frozen: p.Elbow = 18; p.Lean = 3; p.ArmRaise = 25; p.Twitch = 0.5f; break;
            }
            return p;
        }
    }

    /// <summary>Joint references and proportions that define one character's skeleton.</summary>
    public sealed class Skeleton
    {
        public Transform Root, Hips, Spine, Neck, Head, Jaw;
        public Transform ShoulderL, ShoulderR, ElbowL, ElbowR;
        public Transform HipL, HipR, KneeL, KneeR;
        public Transform Tail;               // optional
        public System.Collections.Generic.List<Transform> FingersA = new System.Collections.Generic.List<Transform>(), FingersB = new System.Collections.Generic.List<Transform>();
        public float HipHeight = 1f;
    }

    /// <summary>
    /// Fully procedural skeletal animation: walk and run cycles, idle breathing, head tracking, lunges, jumpscare flail.
    /// No animation clips or Animator needed, so the whole game can be built from code.
    /// </summary>
    public sealed class RigAnimator : MonoBehaviour
    {
        public Skeleton Sk;
        public Mood Current = Mood.Idle;
        public Transform LookTarget;
        public float MaxHeadYaw = 70f, MaxHeadPitch = 30f;
        public float Speed;                // current planar speed, used to scale stride
        public float Seed;                 // desynchronises characters
        public bool Spindly;               // extra-long limbs: wider, whippier swings

        PoseParams cur, tgt;
        float phase, t;
        Spring yaw, pitch, hipY, lean, raise;
        Vector3 baseHipPos; bool init;
        readonly System.Collections.Generic.Dictionary<Transform, Quaternion> rest = new System.Collections.Generic.Dictionary<Transform, Quaternion>(), basis = new System.Collections.Generic.Dictionary<Transform, Quaternion>();

        // Imported skeletons have their own joint axes. For every joint we remember its rest rotation and its rest orientation relative to the
        // character frame (Sk.Root, which has Unity axes: +Y up, +Z forward). A pose rotation D, written in character axes, is then applied as
        // rest * B^-1 * D * B, which equals plain localRotation = D for the primitive characters (B = identity).
        void Register(Transform t) { if (t == null || rest.ContainsKey(t)) return; rest[t] = t.localRotation; basis[t] = Quaternion.Inverse(Sk.Root.rotation) * t.rotation; }
        float wPerform, wPound, wReach, wStagger;
        void SetRotW(Transform t, Quaternion d, float w) { if (t == null) return; Quaternion b = basis[t]; t.localRotation = Quaternion.Slerp(t.localRotation, rest[t] * Quaternion.Inverse(b) * d * b, w); }
        void SetRot(Transform t, Quaternion d) { if (t == null) return; Quaternion b = basis[t]; t.localRotation = rest[t] * Quaternion.Inverse(b) * d * b; }

        void Init()
        {
            if (init || Sk == null) return;
            init = true; baseHipPos = Sk.Hips.localPosition; cur = PoseParams.For(Current);
            foreach (var t in new[] { Sk.Hips, Sk.Spine, Sk.Neck, Sk.Head, Sk.Jaw, Sk.ShoulderL, Sk.ShoulderR, Sk.ElbowL, Sk.ElbowR, Sk.HipL, Sk.HipR, Sk.KneeL, Sk.KneeR, Sk.Tail }) Register(t);
            foreach (var f in Sk.FingersA) Register(f); foreach (var f in Sk.FingersB) Register(f);
            Seed = Seed == 0 ? UnityEngine.Random.value * 100f : Seed;
        }

        public void Play(Mood m) { if (m != Current) { Current = m; } }

        static float Lp(float a, float b, float k) { return a + (b - a) * k; }

        void LateUpdate()
        {
            Init(); if (Sk == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f); t += dt;
            tgt = PoseParams.For(Current);
            float k = 1f - Mathf.Exp(-9f * dt);                      // blend rate between moods
            cur.Stride = Lp(cur.Stride, tgt.Stride, k); cur.Swing = Lp(cur.Swing, tgt.Swing, k); cur.Knee = Lp(cur.Knee, tgt.Knee, k);
            cur.ArmSwing = Lp(cur.ArmSwing, tgt.ArmSwing, k); cur.Elbow = Lp(cur.Elbow, tgt.Elbow, k); cur.ArmRaise = Lp(cur.ArmRaise, tgt.ArmRaise, k);
            cur.Lean = Lp(cur.Lean, tgt.Lean, k); cur.Bob = Lp(cur.Bob, tgt.Bob, k); cur.Crouch = Lp(cur.Crouch, tgt.Crouch, k);
            cur.HeadShake = Lp(cur.HeadShake, tgt.HeadShake, k); cur.Sway = Lp(cur.Sway, tgt.Sway, k); cur.Jaw = Lp(cur.Jaw, tgt.Jaw, k); cur.Twitch = Lp(cur.Twitch, tgt.Twitch, k);

            bool moving = Current == Mood.Walk || Current == Mood.Run || Current == Mood.Stalk || Current == Mood.Hunt || Current == Mood.Search;
            float stride = cur.Stride * (moving ? Mathf.Clamp(0.55f + Speed * 0.18f, 0.6f, 1.6f) : 1f);
            phase += stride * dt;
            float s = Mathf.Sin(phase), c = Mathf.Cos(phase);
            float breath = Mathf.Sin(t * 1.7f + Seed) * 0.5f + 0.5f;
            float spindle = Spindly ? 1.25f : 1f;

            // hips: bob + crouch + breathing
            float bob = Mathf.Abs(Mathf.Sin(phase)) * cur.Bob;
            hipY.Step(bob - cur.Crouch + breath * 0.006f, 6f, 1f, dt);
            Sk.Hips.localPosition = baseHipPos + Sk.Hips.parent.InverseTransformVector(Sk.Root.TransformVector(new Vector3(0f, hipY.Value, 0f)));
            SetRot(Sk.Hips, Quaternion.Euler(0f, 0f, s * cur.Sway * 0.5f) * Quaternion.Euler(0f, Mathf.Sin(t * 0.6f + Seed) * cur.Sway, 0f));

            // spine: forward lean + counter sway
            lean.Step(cur.Lean, 5f, 0.9f, dt);
            SetRot(Sk.Spine, Quaternion.Euler(lean.Value + breath * 1.2f, 0f, -s * cur.Sway * 0.6f));

            // legs
            float sw = cur.Swing * spindle;
            SetRot(Sk.HipL, Quaternion.Euler(s * sw, 0f, 2f));
            SetRot(Sk.HipR, Quaternion.Euler(-s * sw, 0f, -2f));
            SetRot(Sk.KneeL, Quaternion.Euler(Mathf.Max(0f, -c) * cur.Knee + (moving ? 0f : 4f), 0f, 0f));
            SetRot(Sk.KneeR, Quaternion.Euler(Mathf.Max(0f, c) * cur.Knee + (moving ? 0f : 4f), 0f, 0f));

            // arms: swing, raise sideways (claw pose), twitch
            raise.Step(cur.ArmRaise, 7f, 0.8f, dt);
            float tw = cur.Twitch;
            float twL = Mathf.PerlinNoise(t * 9f + Seed, 0.3f) * 2f - 1f, twR = Mathf.PerlinNoise(t * 9f + Seed, 7.7f) * 2f - 1f;
            float asw = cur.ArmSwing * spindle;
            SetRot(Sk.ShoulderL, Quaternion.Euler(-s * asw + twL * tw, 0f, raise.Value * 0.9f + 4f));
            SetRot(Sk.ShoulderR, Quaternion.Euler(s * asw + twR * tw, 0f, -raise.Value * 0.9f - 4f));
            SetRot(Sk.ElbowL, Quaternion.Euler(-(cur.Elbow + Mathf.Max(0f, s) * cur.Elbow * 0.5f) + twL * tw * 0.7f, 0f, 0f));
            SetRot(Sk.ElbowR, Quaternion.Euler(-(cur.Elbow + Mathf.Max(0f, -s) * cur.Elbow * 0.5f) + twR * tw * 0.7f, 0f, 0f));

            // mood layers on top of the base pose. Each layer has a weight that eases in and out, so changing mood never pops.
            float kk = 1f - Mathf.Exp(-6f * dt);
            wPerform = Lp(wPerform, Current == Mood.Perform ? 1f : 0f, kk); wPound = Lp(wPound, Current == Mood.Pound ? 1f : 0f, kk);
            wReach = Lp(wReach, Current == Mood.Reach ? 1f : 0f, kk); wStagger = Lp(wStagger, Current == Mood.Stagger ? 1f : 0f, kk);
            float beat = Mathf.Sin(t * 5.2f + Seed);
            if (wPerform > 0.01f)
            {
                SetRotW(Sk.ShoulderL, Quaternion.Euler(-35f + beat * 38f, 0f, 24f), wPerform); SetRotW(Sk.ShoulderR, Quaternion.Euler(-35f - beat * 38f, 0f, -24f), wPerform);
                SetRotW(Sk.ElbowL, Quaternion.Euler(-70f + beat * 20f, 0f, 0f), wPerform); SetRotW(Sk.ElbowR, Quaternion.Euler(-70f - beat * 20f, 0f, 0f), wPerform);
            }
            if (wPound > 0.01f)
            {
                float ph = Mathf.Repeat(t * 1.15f + Seed, 1f);                                         // one blow per beat: slow wind-up, fast strike, settle
                float swing = ph < 0.6f ? -Ease.InOutSine(ph / 0.6f) : Mathf.Lerp(-1f, 1f, Ease.InQuad((ph - 0.6f) / 0.4f));   // -1 wound back, +1 struck
                SetRotW(Sk.ShoulderL, Quaternion.Euler(-120f + (swing + 1f) * 0.5f * 80f, 0f, 8f), wPound); SetRotW(Sk.ShoulderR, Quaternion.Euler(-120f + (-swing + 1f) * 0.5f * 60f, 0f, -8f), wPound);
                SetRotW(Sk.ElbowL, Quaternion.Euler(-20f - (1f - (swing + 1f) * 0.5f) * 60f, 0f, 0f), wPound); SetRotW(Sk.ElbowR, Quaternion.Euler(-30f, 0f, 0f), wPound);
            }
            if (wReach > 0.01f)
            {
                float ext = 0.5f + 0.5f * Mathf.Sin(t * 1.3f + Seed);
                SetRotW(Sk.ShoulderR, Quaternion.Euler(-95f - ext * 15f, 0f, -6f), wReach); SetRotW(Sk.ElbowR, Quaternion.Euler(-8f - (1f - ext) * 25f, 0f, 0f), wReach);
            }
            if (wStagger > 0.01f)
            {
                float lurch = Mathf.Sin(t * 1.9f + Seed) + 0.5f * Mathf.Sin(t * 3.7f + Seed * 2f);
                SetRotW(Sk.Spine, Quaternion.Euler(lean.Value + lurch * 8f, 0f, lurch * 10f), wStagger);
            }

            // head: look at target (clamped) + jitter, counter-rotating the spine lean
            float wantYaw = 0f, wantPitch = -lean.Value * 0.6f;
            if (LookTarget != null)
            {
                Vector3 local = Sk.Root.InverseTransformPoint(LookTarget.position);
                wantYaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -MaxHeadYaw, MaxHeadYaw);
                wantPitch += Mathf.Clamp(-Mathf.Atan2(local.y - Sk.Root.InverseTransformPoint(Sk.Neck.position).y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg, -MaxHeadPitch, MaxHeadPitch);
            }
            else wantYaw = Mathf.Sin(t * 0.4f + Seed) * (Current == Mood.Search ? 55f : 8f);
            float jx = (Mathf.PerlinNoise(t * 14f, Seed) - 0.5f) * 2f * cur.HeadShake, jy = (Mathf.PerlinNoise(Seed, t * 14f) - 0.5f) * 2f * cur.HeadShake;
            yaw.Step(wantYaw, 3.5f, 0.85f, dt); pitch.Step(wantPitch, 4f, 0.9f, dt);
            SetRot(Sk.Neck, Quaternion.Euler(pitch.Value * 0.5f + jx, yaw.Value * 0.5f + jy, 0f));
            SetRot(Sk.Head, Quaternion.Euler(pitch.Value * 0.5f, yaw.Value * 0.5f, Mathf.Sin(t * 0.9f + Seed) * 2f + (Current == Mood.Scare ? Mathf.Sin(t * 40f) * 6f : 0f)));

            // jaw / beak
            if (Sk.Jaw != null)
            {
                float chatter = Current == Mood.Scare || Current == Mood.Lunge ? 0.5f + 0.5f * Mathf.Sin(t * 28f) : 1f;
                SetRot(Sk.Jaw, Quaternion.Euler(cur.Jaw * chatter * 32f, 0f, 0f));
            }
            if (Sk.FingersA.Count > 0)
            {
                float curl = 18f + (Current == Mood.Lunge || Current == Mood.Scare || Current == Mood.Hunt ? 20f : 0f) + (cur.Twitch * 1.2f) + (moving ? 8f : 0f);
                for (int i = 0; i < Sk.FingersA.Count; i++) { float n = Mathf.PerlinNoise(t * 3f + i, Seed) - 0.5f; SetRot(Sk.FingersA[i], Quaternion.Euler(curl + n * 18f, 0f, 0f)); if (i < Sk.FingersB.Count) SetRot(Sk.FingersB[i], Quaternion.Euler(curl * 1.35f + n * 12f, 0f, 0f)); }
            }
            if (Sk.Tail != null) SetRot(Sk.Tail, Quaternion.Euler(Mathf.Sin(t * 2f + Seed) * 6f, Mathf.Sin(phase * 0.5f) * 14f * (moving ? 1f : 0.2f), 0f));
        }
    }

    /// <summary>One-shot timeline helper for scripted moments (curtain pull, door slam, jumpscare camera).</summary>
    public sealed class Timeline
    {
        public float Time, Duration;
        public bool Done { get { return Time >= Duration; } }
        public float T { get { return Duration <= 0f ? 1f : Mathf.Clamp01(Time / Duration); } }
        public Timeline(float duration) { Duration = duration; }
        public void Tick(float dt) { Time += dt; }
    }
}
