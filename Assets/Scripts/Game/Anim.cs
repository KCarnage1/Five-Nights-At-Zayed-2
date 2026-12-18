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
    public enum Mood { Idle, Stage, Walk, Run, Stalk, Search, Lunge, Scare, Frozen, Hunt }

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
        Quaternion[] baseRot;

        void Init()
        {
            if (init || Sk == null) return;
            init = true; baseHipPos = Sk.Hips.localPosition; cur = PoseParams.For(Current);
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
            Sk.Hips.localPosition = baseHipPos + new Vector3(0f, hipY.Value, 0f);
            Sk.Hips.localRotation = Quaternion.Euler(0f, 0f, s * cur.Sway * 0.5f) * Quaternion.Euler(0f, Mathf.Sin(t * 0.6f + Seed) * cur.Sway, 0f);

            // spine: forward lean + counter sway
            lean.Step(cur.Lean, 5f, 0.9f, dt);
            Sk.Spine.localRotation = Quaternion.Euler(lean.Value + breath * 1.2f, 0f, -s * cur.Sway * 0.6f);

            // legs
            float sw = cur.Swing * spindle;
            Sk.HipL.localRotation = Quaternion.Euler(s * sw, 0f, 2f);
            Sk.HipR.localRotation = Quaternion.Euler(-s * sw, 0f, -2f);
            Sk.KneeL.localRotation = Quaternion.Euler(Mathf.Max(0f, -c) * cur.Knee + (moving ? 0f : 4f), 0f, 0f);
            Sk.KneeR.localRotation = Quaternion.Euler(Mathf.Max(0f, c) * cur.Knee + (moving ? 0f : 4f), 0f, 0f);

            // arms: swing, raise sideways (claw pose), twitch
            raise.Step(cur.ArmRaise, 7f, 0.8f, dt);
            float tw = cur.Twitch;
            float twL = Mathf.PerlinNoise(t * 9f + Seed, 0.3f) * 2f - 1f, twR = Mathf.PerlinNoise(t * 9f + Seed, 7.7f) * 2f - 1f;
            float asw = cur.ArmSwing * spindle;
            Sk.ShoulderL.localRotation = Quaternion.Euler(-s * asw + twL * tw, 0f, raise.Value * 0.9f + 4f);
            Sk.ShoulderR.localRotation = Quaternion.Euler(s * asw + twR * tw, 0f, -raise.Value * 0.9f - 4f);
            Sk.ElbowL.localRotation = Quaternion.Euler(-(cur.Elbow + Mathf.Max(0f, s) * cur.Elbow * 0.5f) + twL * tw * 0.7f, 0f, 0f);
            Sk.ElbowR.localRotation = Quaternion.Euler(-(cur.Elbow + Mathf.Max(0f, -s) * cur.Elbow * 0.5f) + twR * tw * 0.7f, 0f, 0f);

            // head: look at target (clamped) + jitter, counter-rotating the spine lean
            float wantYaw = 0f, wantPitch = -lean.Value * 0.6f;
            if (LookTarget != null)
            {
                Vector3 local = Sk.Neck.parent.InverseTransformPoint(LookTarget.position);
                wantYaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -MaxHeadYaw, MaxHeadYaw);
                wantPitch += Mathf.Clamp(-Mathf.Atan2(local.y - Sk.Neck.localPosition.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg, -MaxHeadPitch, MaxHeadPitch);
            }
            else wantYaw = Mathf.Sin(t * 0.4f + Seed) * (Current == Mood.Search ? 55f : 8f);
            float jx = (Mathf.PerlinNoise(t * 14f, Seed) - 0.5f) * 2f * cur.HeadShake, jy = (Mathf.PerlinNoise(Seed, t * 14f) - 0.5f) * 2f * cur.HeadShake;
            yaw.Step(wantYaw, 3.5f, 0.85f, dt); pitch.Step(wantPitch, 4f, 0.9f, dt);
            Sk.Neck.localRotation = Quaternion.Euler(pitch.Value * 0.5f + jx, yaw.Value * 0.5f + jy, 0f);
            Sk.Head.localRotation = Quaternion.Euler(pitch.Value * 0.5f, yaw.Value * 0.5f, Mathf.Sin(t * 0.9f + Seed) * 2f + (Current == Mood.Scare ? Mathf.Sin(t * 40f) * 6f : 0f));

            // jaw / beak
            if (Sk.Jaw != null)
            {
                float chatter = Current == Mood.Scare || Current == Mood.Lunge ? 0.5f + 0.5f * Mathf.Sin(t * 28f) : 1f;
                Sk.Jaw.localRotation = Quaternion.Euler(cur.Jaw * chatter * 32f, 0f, 0f);
            }
            if (Sk.Tail != null) Sk.Tail.localRotation = Quaternion.Euler(Mathf.Sin(t * 2f + Seed) * 6f, Mathf.Sin(phase * 0.5f) * 14f * (moving ? 1f : 0.2f), 0f);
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
