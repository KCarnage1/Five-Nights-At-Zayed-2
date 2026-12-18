using System;
using System.Collections.Generic;

namespace Fnaz.Core
{
    public enum BState { Dormant, OnStage, Roaming, Chasing, AtDoor, Lunging, Searching, Vanished, Gone }

    /// <summary>Common movement, hop-scheduling and office-door logic. Each animatronic overrides Tick for its own rules.</summary>
    public abstract class Brain
    {
        public readonly Who Id;
        public int Level;
        public V2 Pos, Face = new V2(0, -1);
        public int Node;
        public BState State = BState.Dormant;
        public bool Moving;
        public float SpeedNow;
        protected readonly DinerMap map;
        protected readonly IRng rng;
        protected List<int> path = new List<int>();
        protected int pi;
        protected float timer, knockTimer;
        protected bool hopping;

        protected Brain(Who id, DinerMap m, IRng r, int startNode)
        {
            Id = id; map = m; rng = r; Node = startNode; Pos = m.Pos[startNode];
        }

        public abstract void Tick(float dt, World w, List<GameEvent> ev);
        public bool Active { get { return Level > 0 && State != BState.Dormant && State != BState.OnStage && State != BState.Gone; } }
        public virtual bool Visible { get { return State != BState.Dormant && State != BState.Vanished && State != BState.Gone; } }

        public virtual void Release(List<GameEvent> ev)
        {
            if (State == BState.OnStage) { State = BState.Roaming; ev.Add(new GameEvent(EventKind.Released, (int)Id)); }
        }

        protected void GoTo(int target)
        {
            int from = map.Nearest(Pos);
            path = map.Path(from, target);
            pi = V2.Distance(Pos, map.Pos[from]) < 0.25f ? 1 : 0;
            hopping = pi < path.Count;
        }

        /// <summary>Advance along the current path. Returns true once the path is exhausted.</summary>
        protected bool Follow(float dt, float speed)
        {
            Moving = false; SpeedNow = 0;
            if (pi >= path.Count) { hopping = false; return true; }
            V2 tgt = map.Pos[path[pi]];
            V2 np = V2.MoveTowards(Pos, tgt, speed * dt);
            V2 d = np - Pos;
            if (d.Length > 1e-4f) { Face = d.Normalized; Moving = true; SpeedNow = speed; }
            Pos = np;
            if (V2.Distance(Pos, tgt) < 0.05f) { Node = path[pi]; pi++; }
            if (pi >= path.Count) hopping = false;
            return pi >= path.Count;
        }

        protected void StepToward(int target)
        {
            int from = map.Nearest(Pos);
            if (from == target) return;
            List<int> p = map.Path(from, target);
            if (p.Count < 2) return;
            path = new List<int> { p[0], p[1] };
            pi = V2.Distance(Pos, map.Pos[from]) < 0.25f ? 1 : 0;
            hopping = true;
        }

        protected static bool Protected(World w) { return (w.InOffice && w.DoorClosed) || w.Hiding >= 0; }

        protected bool WithinReach(World w, float r) { return V2.Distance(Pos, w.PlayerPos) < r; }

        protected void FaceTo(V2 p) { V2 d = (p - Pos).Normalized; if (d.Length > 0f) Face = d; }

        /// <summary>Handles standing at the office door. Returns true if it consumed the tick.</summary>
        protected bool OfficeDoor(float dt, World w, List<GameEvent> ev, float leaveRate)
        {
            if (State == BState.AtDoor)
            {
                FaceTo(map.Pos[DinerMap.Office]);
                if (!w.InOffice || !w.DoorClosed)
                {
                    if (w.InOffice) { State = BState.Lunging; timer = 0.9f; return true; }
                    State = BState.Roaming; return false;
                }
                knockTimer -= dt;
                if (knockTimer <= 0f) { ev.Add(new GameEvent(EventKind.DoorKnock, (int)Id)); knockTimer = 3.5f + rng.Value() * 3f; }
                if (rng.Value() < AiMath.Hazard(leaveRate, dt))
                {
                    State = BState.Roaming; StepToward(DinerMap.DiningC);
                    ev.Add(new GameEvent(EventKind.Lost, (int)Id));
                }
                return true;
            }
            if (State == BState.Lunging)
            {
                FaceTo(map.Pos[DinerMap.Office]);
                if (w.DoorClosed) { State = BState.AtDoor; knockTimer = 1f; return true; }
                timer -= dt;
                if (timer <= 0f) { State = BState.Gone; ev.Add(new GameEvent(EventKind.Caught, (int)Id)); }
                return true;
            }
            if (w.InOffice && map.Nearest(Pos) == DinerMap.Entry && V2.Distance(Pos, map.Pos[DinerMap.Entry]) < 0.6f && !hopping)
            {
                if (w.DoorClosed) { State = BState.AtDoor; knockTimer = 1.2f; }
                else { State = BState.Lunging; timer = 0.9f; }
                return true;
            }
            return false;
        }

        protected bool TryCatch(World w, List<GameEvent> ev, float radius)
        {
            if (Protected(w)) return false;
            if (w.UnderTable) radius = Math.Max(radius, 2.2f);   // they bump into a table-hider
            if (!WithinReach(w, radius)) return false;
            State = BState.Gone; ev.Add(new GameEvent(EventKind.Caught, (int)Id));
            return true;
        }
    }

    /// <summary>Zayed the Camel: a weeping angel. Hops toward you, but only while you are not looking at him.</summary>
    public sealed class CamelBrain : Brain
    {
        public CamelBrain(DinerMap m, IRng r) : base(Who.Camel, m, r, DinerMap.StageA) { State = BState.OnStage; }

        public override void Tick(float dt, World w, List<GameEvent> ev)
        {
            Moving = false;
            if (!Active) return;
            if (OfficeDoor(dt, w, ev, 0.10f)) return;
            if (w.Seen[(int)Who.Camel]) { FaceTo(w.PlayerPos); return; }   // frozen under your gaze

            if (w.Sees[(int)Who.Camel] && V2.Distance(Pos, w.PlayerPos) < 14f && !w.InOffice)
            {
                State = BState.Chasing;
                V2 np = V2.MoveTowards(Pos, w.PlayerPos, 4.8f * dt);
                Face = (np - Pos).Normalized; Pos = np; Moving = true; SpeedNow = 4.8f; hopping = false;
                TryCatch(w, ev, 1.1f);
                return;
            }
            if (State == BState.Chasing) State = BState.Roaming;
            if (!hopping)
            {
                float lam = AiMath.Lambda(0.20f, Level, w.Hour);
                int target = w.InOffice ? DinerMap.Entry : w.PlayerNode;
                if (rng.Value() < AiMath.Hazard(lam, dt)) StepToward(target);
            }
            if (hopping) Follow(dt, 4.2f);
            TryCatch(w, ev, 1.0f);
        }
    }

    /// <summary>Bubbles the Cat: lured by sprinting noise and the flashlight beam. Silence makes her wander.</summary>
    public sealed class CatBrain : Brain
    {
        int lured = -1;
        public void Lure(int node) { lured = node; }
        public CatBrain(DinerMap m, IRng r) : base(Who.Cat, m, r, DinerMap.StageB) { State = BState.OnStage; }

        public override void Tick(float dt, World w, List<GameEvent> ev)
        {
            Moving = false;
            if (!Active) return;
            if (OfficeDoor(dt, w, ev, 0.16f)) return;

            if (w.Sees[(int)Who.Cat] && V2.Distance(Pos, w.PlayerPos) < 9f && !w.InOffice && w.Hiding < 0)
            {
                State = BState.Chasing;
                V2 np = V2.MoveTowards(Pos, w.PlayerPos, 5.0f * dt);
                Face = (np - Pos).Normalized; Pos = np; Moving = true; SpeedNow = 5.0f; hopping = false;
                TryCatch(w, ev, 1.1f);
                return;
            }
            if (State == BState.Chasing) State = BState.Roaming;

            if (w.Noise > 0.35f) lured = w.InOffice ? DinerMap.Entry : w.PlayerNode;
            if (w.Distraction >= 0) lured = w.Distraction;

            if (!hopping)
            {
                float lam = AiMath.Lambda(0.22f, Level, w.Hour) * (1f + 3f * w.Noise + (w.Flash ? 1.5f : 0f));
                if (rng.Value() < AiMath.Hazard(lam, dt))
                {
                    int here = map.Nearest(Pos);
                    if (lured >= 0 && lured != here) StepToward(lured);
                    else
                    {
                        lured = -1;
                        List<int> adj = map.Adj[here];
                        int pick = adj[(int)(rng.Value() * adj.Count) % adj.Count];
                        if (pick == DinerMap.Office || pick == DinerMap.Generator) pick = DinerMap.DiningC;
                        StepToward(pick);
                    }
                }
            }
            if (hopping) Follow(dt, 3.6f);
            TryCatch(w, ev, 1.0f);
        }
    }

    /// <summary>Taffy the Goat: a patient searcher with a memory for your favourite lockers.</summary>
    public sealed class GoatBrain : Brain
    {
        public readonly int[] Uses = new int[3];
        int prevHiding = -1, spotTarget = -1, attemptsLeft;
        float cooldown;
        V2 lastSeen;

        public GoatBrain(DinerMap m, IRng r) : base(Who.Goat, m, r, DinerMap.StageC) { State = BState.OnStage; }

        int PickSpot(int exclude)
        {
            float total = 0; var wgt = new float[3];
            for (int i = 0; i < 3; i++) { wgt[i] = i == exclude ? 0f : 1f + 2f * Uses[i] + (1f / (1f + V2.Distance(map.HidePos[i], lastSeen) * 0.15f)); total += wgt[i]; }
            float roll = rng.Value() * total;
            for (int i = 0; i < 3; i++) { roll -= wgt[i]; if (roll <= 0f) return i; }
            return 0;
        }

        public override void Tick(float dt, World w, List<GameEvent> ev)
        {
            Moving = false;
            if (w.Hiding != prevHiding)
            {
                if (w.Hiding >= 0) Uses[w.Hiding]++;      // she remembers every time you used a locker
                prevHiding = w.Hiding;
            }
            if (cooldown > 0f) cooldown -= dt;
            if (!Active) return;
            if (OfficeDoor(dt, w, ev, 0.14f)) return;

            bool sees = w.Sees[(int)Who.Goat] && V2.Distance(Pos, w.PlayerPos) < 16f && !w.InOffice && w.Hiding < 0;
            if (sees) lastSeen = w.PlayerPos;

            if (State == BState.Searching)
            {
                FaceTo(map.HidePos[spotTarget]);
                timer -= dt;
                if (timer > 0f) return;
                bool here = w.Hiding == spotTarget;
                if (here)
                {
                    float p0 = 0.12f + 0.025f * Level;
                    float p = w.HidingUnseen ? AiMath.RepeatCheck(p0, Uses[spotTarget] - 1) : 1f;
                    ev.Add(new GameEvent(EventKind.GoatCheck, spotTarget, p));
                    if (rng.Value() < p) { State = BState.Gone; ev.Add(new GameEvent(EventKind.Caught, (int)Who.Goat)); return; }
                }
                attemptsLeft--;
                if (attemptsLeft > 0 && w.Hiding >= 0) { spotTarget = PickSpot(spotTarget); GoTo(map.HideNode[spotTarget]); State = BState.Chasing; }
                else { State = BState.Roaming; cooldown = 12f; ev.Add(new GameEvent(EventKind.Lost, (int)Who.Goat)); StepToward(DinerMap.DiningC); }
                return;
            }

            if (sees && cooldown <= 0f)
            {
                State = BState.Chasing;
                V2 np = V2.MoveTowards(Pos, w.PlayerPos, 4.6f * dt);
                Face = (np - Pos).Normalized; Pos = np; Moving = true; SpeedNow = 4.6f; hopping = false;
                TryCatch(w, ev, 1.1f);
                return;
            }
            if (State == BState.Chasing && w.Hiding >= 0 && cooldown <= 0f)
            {
                if (!hopping && spotTarget < 0) { spotTarget = PickSpot(-1); attemptsLeft = 2; GoTo(map.HideNode[spotTarget]); }
                if (hopping) Follow(dt, 4.6f);
                if (!hopping && V2.Distance(Pos, map.Pos[map.HideNode[spotTarget]]) < 1.5f)
                { State = BState.Searching; timer = 3.5f; }
                return;
            }
            if (State == BState.Chasing) { State = BState.Roaming; spotTarget = -1; }
            if (State == BState.Roaming && spotTarget >= 0 && !hopping) spotTarget = -1;

            if (!hopping)
            {
                float lam = AiMath.Lambda(0.18f, Level, w.Hour);
                if (rng.Value() < AiMath.Hazard(lam, dt))
                {
                    int here = map.Nearest(Pos);
                    // patrol: drift toward the player's wing but never beeline
                    int target = w.Distraction >= 0 ? w.Distraction : (rng.Value() < 0.45f ? (w.InOffice ? DinerMap.Entry : w.PlayerNode) : map.HideNode[(int)(rng.Value() * 3) % 3]);
                    if (target == here) { List<int> a = map.Adj[here]; target = a[(int)(rng.Value() * a.Count) % a.Count]; }
                    if (target == DinerMap.Office || target == DinerMap.Generator) target = DinerMap.Entry;
                    StepToward(target);
                }
            }
            if (hopping) Follow(dt, 3.0f);
            TryCatch(w, ev, 1.0f);
        }
    }

    /// <summary>
    /// Abdulla the Falcon, Night 5 only: the stalker. Appears behind you after the power boots.
    /// Meet his eyes and he vanishes for ~3 s, then returns right behind you for the jumpscare.
    /// Counterplay: break line of sight, shut the office door, or hide.
    /// </summary>
    public sealed class FalconBrain : Brain
    {
        public const float VanishSeconds = 3.0f, GazeSeconds = 0.30f, LungeSeconds = 0.55f;
        public bool Armed;
        float gaze, grace, retreat, repath;
        public float VanishLeft { get { return State == BState.Vanished ? timer : 0f; } }

        public FalconBrain(DinerMap m, IRng r) : base(Who.Falcon, m, r, DinerMap.Storage) { State = BState.Dormant; }

        public void Arm() { Armed = true; grace = 0f; }

        public void SpawnBehind(World w, List<GameEvent> ev)
        {
            int n = map.NodeBehind(w.PlayerPos, w.Facing, 5f, 14f);
            Node = n; Pos = map.Pos[n]; State = BState.Chasing; GoTo(map.Nearest(w.PlayerPos));
            ev.Add(new GameEvent(EventKind.FalconSpawn, n));
        }

        public override bool Visible { get { return State == BState.Chasing || State == BState.AtDoor || State == BState.Lunging || State == BState.Roaming; } }

        public override void Tick(float dt, World w, List<GameEvent> ev)
        {
            Moving = false;
            if (State == BState.Dormant) return;
            if (State == BState.Gone) return;

            // Vanished: invisible, counting down to the return.
            if (State == BState.Vanished)
            {
                timer -= dt;
                if (timer > 0f) return;
                Reappear(w, ev);
                return;
            }
            if (State == BState.Lunging)
            {
                FaceTo(w.PlayerPos);
                if (Protected(w)) { State = BState.AtDoor; knockTimer = 1.0f; retreat = 6f; return; }
                timer -= dt;
                if (timer <= 0f) { State = BState.Gone; ev.Add(new GameEvent(EventKind.Caught, (int)Who.Falcon)); }
                return;
            }
            if (State == BState.AtDoor)
            {
                // Blocked by a shut door / locker: he waits, knocks, and loses patience.
                FaceTo(w.PlayerPos);
                if (!Protected(w)) { State = BState.Lunging; timer = 0.4f; return; }
                knockTimer -= dt;
                if (knockTimer <= 0f) { ev.Add(new GameEvent(EventKind.DoorKnock, (int)Who.Falcon)); knockTimer = 2.5f; }
                retreat -= dt;
                if (retreat <= 0f)
                {
                    State = BState.Roaming; grace = 4f; gaze = 0f;
                    ev.Add(new GameEvent(EventKind.Lost, (int)Who.Falcon));
                    int from = map.Nearest(Pos); StepToward(map.Adj[from].Count > 0 ? map.Adj[from][0] : from);
                }
                return;
            }

            // Eye contact check.
            if (w.EyeContact && w.Hiding < 0)
            {
                gaze += dt;
                if (gaze >= GazeSeconds) { Vanish(ev); return; }
            }
            else gaze = Math.Max(0f, gaze - dt * 2f);

            if (grace > 0f) grace -= dt;
            // He stalks relentlessly, a touch slower than a sprint.
            repath -= dt;
            if (repath <= 0f || pi >= path.Count) { GoTo(map.Nearest(w.PlayerPos)); repath = 0.6f; }
            bool arrived = Follow(dt, grace > 0f ? 2.2f : 5.0f);
            if (arrived || V2.Distance(Pos, w.PlayerPos) < 4f)
            {
                V2 np = V2.MoveTowards(Pos, w.PlayerPos, (grace > 0f ? 2.2f : 5.0f) * dt);
                Face = (np - Pos).Normalized; Pos = np; Moving = true; SpeedNow = 5.0f; hopping = false;
            }
            if (WithinReach(w, 1.2f))
            {
                if (Protected(w)) { State = BState.AtDoor; knockTimer = 0.8f; retreat = 6f; }
                else { State = BState.Lunging; timer = 0.3f; }
            }
        }

        void Vanish(List<GameEvent> ev)
        {
            State = BState.Vanished; timer = VanishSeconds; gaze = 0f; hopping = false;
            ev.Add(new GameEvent(EventKind.FalconVanish, 0, VanishSeconds));
        }

        void Reappear(World w, List<GameEvent> ev)
        {
            if (w.InOffice && w.DoorClosed)
            {
                Node = DinerMap.Entry; Pos = map.Pos[Node]; State = BState.AtDoor; knockTimer = 0.6f; retreat = 6f;
            }
            else if (w.Hiding >= 0)
            {
                Pos = map.HidePos[w.Hiding]; State = BState.AtDoor; knockTimer = 0.6f; retreat = 6f;
            }
            else
            {
                V2 behind = w.PlayerPos - w.Facing * 1.5f;
                Pos = behind; State = BState.Lunging; timer = LungeSeconds;
            }
            ev.Add(new GameEvent(EventKind.FalconReturn, 0));
            FaceTo(w.PlayerPos);
        }
    }
}
