using System;
using System.Collections.Generic;

namespace Fnaz.Core
{
    /// <summary>Flat (x,z) vector so the AI core has no UnityEngine dependency.</summary>
    public struct V2
    {
        public float X, Z;
        public V2(float x, float z) { X = x; Z = z; }
        public static V2 operator +(V2 a, V2 b) { return new V2(a.X + b.X, a.Z + b.Z); }
        public static V2 operator -(V2 a, V2 b) { return new V2(a.X - b.X, a.Z - b.Z); }
        public static V2 operator *(V2 a, float s) { return new V2(a.X * s, a.Z * s); }
        public float Length { get { return (float)Math.Sqrt(X * X + Z * Z); } }
        public static float Distance(V2 a, V2 b) { return (a - b).Length; }
        public static float Dot(V2 a, V2 b) { return a.X * b.X + a.Z * b.Z; }
        public V2 Normalized { get { float l = Length; return l < 1e-5f ? new V2(0, 0) : new V2(X / l, Z / l); } }
        public static V2 MoveTowards(V2 from, V2 to, float maxDelta)
        {
            V2 d = to - from; float l = d.Length;
            return l <= maxDelta || l < 1e-5f ? to : from + d * (maxDelta / l);
        }
    }

    public interface IRng { float Value(); }

    /// <summary>Deterministic xorshift RNG: same seed, same night. Makes the AI testable.</summary>
    public sealed class XorShift : IRng
    {
        uint s;
        public XorShift(uint seed) { s = seed == 0 ? 0x9E3779B9u : seed; }
        public float Value()
        {
            s ^= s << 13; s ^= s >> 17; s ^= s << 5;
            return (s & 0xFFFFFF) / (float)0x1000000;
        }
    }

    /// <summary>The maths every animatronic shares.</summary>
    public static class AiMath
    {
        /// <summary>Probability that a Poisson event with rate lambda (per second) fires during dt seconds.</summary>
        public static float Hazard(float lambda, float dt)
        {
            if (lambda <= 0f || dt <= 0f) return 0f;
            return 1f - (float)Math.Exp(-lambda * dt);
        }

        /// <summary>Rate per second: base * level/20, getting 12% hungrier every in-game hour.</summary>
        public static float Lambda(float baseRate, int level, int hour)
        {
            if (level <= 0) return 0f;
            return baseRate * (level / 20f) * (1f + 0.12f * hour);
        }

        public static float Clamp01(float v) { return v < 0f ? 0f : (v > 1f ? 1f : v); }
        public static float Approach(float cur, float target, float maxDelta)
        {
            if (cur < target) return Math.Min(cur + maxDelta, target);
            return Math.Max(cur - maxDelta, target);
        }

        /// <summary>Chance a searcher opens a hiding spot you already used: 1-(1-p0)^(1+uses).</summary>
        public static float RepeatCheck(float p0, int uses)
        {
            return 1f - (float)Math.Pow(1f - Clamp01(p0), 1 + Math.Max(0, uses));
        }
    }

    public enum Who { Camel = 0, Cat = 1, Goat = 2, Falcon = 3, Count = 4 }

    public enum EventKind
    {
        Caught, CurtainKnock, CurtainBreak, Released, PowerOut, HourChanged, NightWon,
        FalconSpawn, FalconVanish, FalconReturn, MissionStep, BootComplete, LightsOut,
        GoatCheck, Spotted, DoorKnock, Lost
    }

    public struct GameEvent
    {
        public EventKind Kind; public int A; public float B;
        public GameEvent(EventKind k, int a = 0, float b = 0f) { Kind = k; A = a; B = b; }
        public override string ToString() { return Kind + "(" + A + ")"; }
    }

    /// <summary>What the Unity layer tells the AI about the player each frame.</summary>
    public sealed class World
    {
        public V2 PlayerPos, Facing = new V2(0, 1);
        public int PlayerNode;
        public bool InOffice, DoorClosed, Flash, Sprinting, Moving, PowerOn = true;
        /// <summary>Hiding spot index or -1.</summary>
        public int Hiding = -1;
        /// <summary>True if nobody was watching when the player ducked in.</summary>
        public bool HidingUnseen = true;
        /// <summary>Crouched under a dining table: hidden unless something walks right up to you.</summary>
        public bool UnderTable;
        public bool LookedBehind;
        public bool[] Seen = new bool[(int)Who.Count];       // animatronic is inside the player's view
        public bool[] Sees = new bool[(int)Who.Count];       // animatronic has line of sight to the player
        public bool EyeContact;                              // player stares at the Falcon's eyes
        /// <summary>Node a thrown glass landed at (or -1). Cat and Goat go to investigate.</summary>
        public int Distraction = -1;
        public float Noise;                                  // 0..1, derived by the Director
        public int Hour;
    }
}
