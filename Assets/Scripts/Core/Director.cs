using System;
using System.Collections.Generic;

namespace Fnaz.Core
{
    public sealed class NightConfig
    {
        public int Night = 1;
        public int[] Levels = new int[(int)Who.Count];
        public float HourSeconds = 60f;
        public float GraceSeconds = 25f;
        public bool Custom;

        public static NightConfig ForNight(int n)
        {
            var c = new NightConfig { Night = n };
            //                      Camel Cat Goat Falcon
            int[][] t = { new[]{3,0,0,0}, new[]{5,3,0,0}, new[]{7,5,4,0}, new[]{9,8,7,0}, new[]{11,10,9,10} };
            int[] row = t[Math.Max(0, Math.Min(4, n - 1))];
            for (int i = 0; i < row.Length; i++) c.Levels[i] = row[i];
            return c;
        }
    }

    public sealed class Curtain
    {
        public bool Closed;
        public float Pressure;
        public bool Knock1, Knock2;
    }

    public enum Mission { None, GoToGenerator, Booting, Dark }
    public enum Fault { None, NeedReset, Resetting, NeedBreaker }

    /// <summary>
    /// Owns one night: the clock, power, curtains, the four brains and the Night 5 mission.
    /// Pure logic; the Unity layer feeds it a World each frame and reads the results.
    /// </summary>
    public sealed class Director
    {
        public const int Hours = 6;
        public readonly NightConfig Cfg;
        public readonly DinerMap Map = new DinerMap();
        public readonly Brain[] Brains = new Brain[(int)Who.Count];
        public readonly Curtain[] Curtains = { new Curtain(), new Curtain(), new Curtain() };
        public readonly List<GameEvent> Events = new List<GameEvent>();
        readonly IRng rng;

        public float Elapsed, Power = 100f, Battery = 100f, Noise;
        public bool DoorClosed, MonitorUp, FlashOn, PowerOut, Dead, Won;
        public Who KilledBy;
        public Mission Phase = Mission.None;
        public float BootProgress;
        /// <summary>Every night starts with the power down: nothing moves and the clock is frozen until the generator is booted.</summary>
        public bool Armed, PowerBooted;
        public float BootSeconds = 4f, SurgeDelay = 4f; float surge = -1f; bool started;
        // Night 5 hourly power fault: engage the reset at the office monitor, wait, then throw the breaker by the main stage.
        public Fault PowerFault = Fault.None;
        public const float ResetHold = 3f, ResetWait = 21f;
        public float ResetProgress, ResetTimer;
        public int FaultsFixed;
        public float Sanity = 1f, Stationary;
        int lastNode = -1;
        bool falconSpawned; float falconWait;
        int lastHour;

        public int Hour { get { return Math.Min(Hours, (int)(Elapsed / Cfg.HourSeconds)); } }
        public bool Dark { get { return Phase == Mission.Dark; } }
        public bool InGrace { get { return Elapsed < Cfg.GraceSeconds; } }

        public Director(NightConfig cfg, uint seed)
        {
            Cfg = cfg; rng = new XorShift(seed);
            Brains[0] = new CamelBrain(Map, rng);
            Brains[1] = new CatBrain(Map, rng);
            Brains[2] = new GoatBrain(Map, rng);
            Brains[3] = new FalconBrain(Map, rng);
            for (int i = 0; i < Brains.Length; i++) Brains[i].Level = cfg.Levels[i];
            Phase = Mission.GoToGenerator; Armed = false;                         // boot the generator first, every night
            BootSeconds = cfg.Levels[(int)Who.Falcon] > 0 ? 5f : 3.5f;
        }

        public FalconBrain Falcon { get { return (FalconBrain)Brains[3]; } }
        public GoatBrain Goat { get { return (GoatBrain)Brains[2]; } }

        // ---- player actions -------------------------------------------------
        public void SetCurtain(int i, bool closed) { Curtains[i].Closed = closed; if (closed) Curtains[i].Pressure = Math.Min(Curtains[i].Pressure, 0.999f); }
        public void Tighten(int i) { var c = Curtains[i]; c.Pressure = 0f; c.Knock1 = c.Knock2 = false; }
        public void SetDoor(bool closed) { DoorClosed = closed && !PowerOut && PowerFault == Fault.None; }
        public void SetMonitor(bool up) { MonitorUp = up && !PowerOut && PowerFault == Fault.None; }
        public void SetFlash(bool on) { FlashOn = on && Battery > 0f; }

        /// <summary>Night 5: hold at the generator. Returns true when the boot completes.</summary>
        public bool Boot(float dt)
        {
            if (PowerBooted || (Phase != Mission.GoToGenerator && Phase != Mission.Booting)) return false;
            Phase = Mission.Booting;
            BootProgress += dt / BootSeconds;
            if (BootProgress >= 1f)
            {
                BootProgress = 1f; PowerBooted = true; Armed = true; Events.Add(new GameEvent(EventKind.BootComplete));
                if (Cfg.Levels[(int)Who.Falcon] > 0) { Phase = Mission.Booting; surge = SurgeDelay; }      // the lights come on... and then the generator overloads
                else Phase = Mission.None;
                return true;
            }
            return false;
        }
        /// <summary>Hold at the office monitor. Returns true when the reset engages.</summary>
        public bool EngageReset(float dt)
        {
            if (PowerFault != Fault.NeedReset && PowerFault != Fault.Resetting) return false;
            ResetProgress += dt / ResetHold;
            if (ResetProgress >= 1f) { PowerFault = Fault.NeedBreaker; ResetTimer = ResetWait; ResetProgress = 0f; Events.Add(new GameEvent(EventKind.MissionStep, 3)); return true; }
            PowerFault = Fault.Resetting; return false;
        }
        public void ReleaseReset() { if (PowerFault == Fault.Resetting) { PowerFault = Fault.NeedReset; ResetProgress = 0f; } }
        /// <summary>Throw the breaker. Only works once the reset timer has run out.</summary>
        public bool ThrowBreaker()
        {
            if (PowerFault != Fault.NeedBreaker || ResetTimer > 0f) return false;
            PowerFault = Fault.None; FaultsFixed++; Sanity = Math.Min(1f, Sanity + 0.35f); Events.Add(new GameEvent(EventKind.MissionStep, 4));
            return true;
        }
        public bool FaultActive { get { return PowerFault != Fault.None; } }

        public void CancelBoot() { if (Phase == Mission.Booting) { Phase = Mission.GoToGenerator; BootProgress = Math.Max(0f, BootProgress - 0.2f); } }

        // ---- simulation -----------------------------------------------------
        public void Tick(float dt, World w)
        {
            Events.Clear();
            if (Dead || Won) return;
            if (!started) { started = true; Events.Add(new GameEvent(EventKind.MissionStep, 1)); }
            if (!Armed) return;                                  // power is down: the clock and the animatronics wait for you
            if (surge > 0f) { surge -= dt; if (surge <= 0f) { surge = -1f; Phase = Mission.Dark; Events.Add(new GameEvent(EventKind.LightsOut)); Falcon.Arm(); falconWait = 0f; } }
            Elapsed += dt;
            w.Hour = Hour;
            if (Hour != lastHour) { lastHour = Hour; Events.Add(new GameEvent(EventKind.HourChanged, Hour)); }


            // Night 5: a power fault strikes at the start of every hour after the boot.
            if (Phase == Mission.Dark && Hour > FaultHour() && PowerFault == Fault.None && Hour < Hours)
            { FaultHour(Hour); PowerFault = Fault.NeedReset; ResetProgress = 0f; DoorClosed = false; MonitorUp = false; Events.Add(new GameEvent(EventKind.PowerOut, 1)); }
            if (PowerFault == Fault.NeedBreaker && ResetTimer > 0f) ResetTimer = Math.Max(0f, ResetTimer - dt);
            UpdateSanity(dt, w);
            UpdatePowerAndBattery(dt, w);
            UpdateNoise(dt, w);
            w.Noise = Noise; w.DoorClosed = DoorClosed; w.Flash = FlashOn; w.PowerOn = !PowerOut;
            UpdateCurtains(dt);

            if (Phase == Mission.Dark && Falcon.Armed && !falconSpawned)
            {
                falconWait += dt;
                if (w.LookedBehind || falconWait > 9f) { Falcon.SpawnBehind(w, Events); falconSpawned = true; }
            }

            for (int i = 0; i < Brains.Length; i++)
            {
                if (Brains[i].Level <= 0) continue;
                if (i == (int)Who.Falcon && !falconSpawned) continue;
                if (Brains[i].State == BState.Gone) continue;
                Brains[i].Tick(dt, w, Events);
            }

            for (int i = 0; i < Events.Count; i++)
                if (Events[i].Kind == EventKind.Caught) { Dead = true; KilledBy = (Who)Events[i].A; return; }

            if (Elapsed >= Hours * Cfg.HourSeconds) { Won = true; Events.Add(new GameEvent(EventKind.NightWon)); }
        }

        int faultHourSeen = 0;
        int FaultHour(int set = -1) { if (set >= 0) faultHourSeen = set; return faultHourSeen; }

        /// <summary>Staying put in the dark drains sanity; moving and fixing the power restores it. Camping also draws the Cat.</summary>
        void UpdateSanity(float dt, World w)
        {
            if (w.PlayerNode == lastNode && w.Hiding < 0 && !w.Moving) Stationary += dt; else { Stationary = 0f; lastNode = w.PlayerNode; }
            if (Dark)
            {
                float drain = (Stationary > 8f ? 0.012f : 0f) + (PowerFault != Fault.None ? 0.004f : 0f);
                Sanity = AiMath.Clamp01(Sanity - drain * dt + (w.Moving ? 0.003f * dt : 0f));
            }
            // anti-camping: after half a minute in one spot the Cat is drawn straight to you
            if (Stationary > 30f && Brains[(int)Who.Cat].Level > 0 && Brains[(int)Who.Cat].State != BState.OnStage)
            { ((CatBrain)Brains[(int)Who.Cat]).Lure(w.InOffice ? DinerMap.Entry : w.PlayerNode); }
            else if (Stationary > 30f && Brains[(int)Who.Cat].State == BState.OnStage && Brains[(int)Who.Cat].Level > 0)
            { Brains[(int)Who.Cat].Release(Events); Stationary = 20f; }
        }

        void UpdatePowerAndBattery(float dt, World w)
        {
            float use = 0.05f + (DoorClosed ? 0.30f : 0f) + (MonitorUp ? 0.12f : 0f);
            Power = Math.Max(0f, Power - use * dt);
            if (Power <= 0f && !PowerOut)
            {
                PowerOut = true; DoorClosed = false; MonitorUp = false;
                Events.Add(new GameEvent(EventKind.PowerOut));
                for (int i = 0; i < 3; i++) Brains[i].Release(Events);
            }
            if (FlashOn) { Battery = Math.Max(0f, Battery - 0.9f * dt); if (Battery <= 0f) FlashOn = false; }
            else Battery = Math.Min(100f, Battery + 0.35f * dt);
        }

        void UpdateNoise(float dt, World w)
        {
            float target = w.Sprinting ? 1f : (w.Moving ? 0.3f : 0f);
            Noise = AiMath.Approach(Noise, target, (target > Noise ? 2.0f : 0.8f) * dt);
        }

        void UpdateCurtains(float dt)
        {
            for (int i = 0; i < 3; i++)
            {
                Brain b = Brains[i]; Curtain c = Curtains[i];
                if (b.Level <= 0 || b.State != BState.OnStage) continue;
                if (InGrace) continue;
                if (c.Closed)
                {
                    float rate = (0.0025f + 0.0055f * b.Level / 20f) * (1f + 0.12f * Hour);
                    c.Pressure += rate * dt;
                    if (!c.Knock1 && c.Pressure > 0.5f) { c.Knock1 = true; Events.Add(new GameEvent(EventKind.CurtainKnock, i, c.Pressure)); }
                    if (!c.Knock2 && c.Pressure > 0.8f) { c.Knock2 = true; Events.Add(new GameEvent(EventKind.CurtainKnock, i, c.Pressure)); }
                    if (c.Pressure >= 1f) { c.Closed = false; c.Pressure = 0f; c.Knock1 = c.Knock2 = false; Events.Add(new GameEvent(EventKind.CurtainBreak, i)); b.Release(Events); }
                }
                else if (rng.Value() < AiMath.Hazard(AiMath.Lambda(0.07f, b.Level, Hour), dt))
                {
                    Events.Add(new GameEvent(EventKind.CurtainBreak, i)); b.Release(Events);
                }
            }
        }
    }
}
