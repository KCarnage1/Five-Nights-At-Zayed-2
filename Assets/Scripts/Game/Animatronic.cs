using UnityEngine;
using Fnaz.Core;

namespace Fnaz.Game
{
    /// <summary>Puts a Core brain on screen: movement, mood, curtain visibility, looks, voice barks.</summary>
    public sealed class AnimatronicView : MonoBehaviour
    {
        public Brain Brain; public Characters.Built Body; public Who Id;
        public Transform LookAt; public bool Frozen; public Diner Diner;
        /// <summary>When true the jumpscare director positions this body; the brain no longer drives it.</summary>
        public bool Scripted;
        /// <summary>Cutscenes can pin a mood regardless of what the brain is doing.</summary>
        public Mood? ForceMood;
        string[] barks; float barkT;
        Vector3 vel; float yaw; float eyePulse;
        public string[] Barks { set { barks = value; } }

        public static AnimatronicView Create(Brain brain, Characters.Built body, Diner d)
        {
            var v = body.Root.AddComponent<AnimatronicView>(); v.Brain = brain; v.Body = body; v.Id = brain.Id; v.Diner = d;
            v.yaw = body.Root.transform.eulerAngles.y; v.barkT = 8f + Random.value * 10f; return v;
        }

        void Update()
        {
            if (Brain == null) return;
            if (Scripted) { foreach (var r0 in GetComponentsInChildren<Renderer>(true)) r0.enabled = true; Body.Anim.Play(Mood.Scare); Body.Anim.LookTarget = LookAt; return; }
            bool onStage = Brain.State == BState.OnStage;
            float y = onStage ? 0.5f : 0f;
            Vector3 target = new Vector3(Brain.Pos.X, y, Brain.Pos.Z);
            transform.position = target;
            bool show = Brain.Visible || onStage;
            if (Id == Who.Falcon) show = Brain.Visible;
            Body.Root.SetActive(show || true);
            foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = show;
            if (Body.EyeLight != null) Body.EyeLight.enabled = show;

            // facing
            Vector2 f = new Vector2(Brain.Face.X, Brain.Face.Z);
            float wantYaw = onStage ? 180f : (f.sqrMagnitude > 0.0001f ? Mathf.Atan2(f.x, f.y) * Mathf.Rad2Deg : yaw);
            if (Id == Brain.Id && Id != Who.Falcon && (Brain.State == BState.Chasing || Brain.State == BState.Lunging) && LookAt != null)
            { Vector3 d = LookAt.position - transform.position; wantYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }
            yaw = Mathf.LerpAngle(yaw, wantYaw, 1f - Mathf.Exp(-8f * Time.deltaTime));
            transform.rotation = Quaternion.Euler(0, yaw, 0);

            // mood
            Mood m = Mood.Idle;
            switch (Brain.State)
            {
                case BState.OnStage: m = Mood.Stage; break;
                case BState.Roaming: m = Brain.Moving ? (Id == Who.Falcon ? Mood.Stalk : Mood.Walk) : Mood.Search; break;
                case BState.Chasing: m = Id == Who.Falcon ? Mood.Hunt : Mood.Run; break;
                case BState.Lunging: m = Mood.Lunge; break;
                case BState.AtDoor: m = Mood.Pound; break;
                case BState.Searching: m = Mood.Reach; break;
            }
            if (Frozen && Id == Who.Camel && !onStage) m = Mood.Frozen;
            if (ForceMood.HasValue) m = ForceMood.Value;
            Body.Anim.Speed = Brain.SpeedNow; Body.Anim.Play(m); Body.Anim.LookTarget = onStage || m == Mood.Frozen || m == Mood.Lunge || m == Mood.Hunt ? LookAt : null;

            // falcon: eyes burn brighter the closer and faster he is
            if (Id == Who.Falcon && Body.EyeMat != null)
            {
                eyePulse += Time.deltaTime * (Brain.State == BState.Chasing ? 14f : 5f);
                float k = 0.6f + 0.4f * Mathf.Sin(eyePulse);
                Body.EyeMat.SetColor("_EmissionColor", new Color(1f, 0.55f, 0.08f) * (2f + 4f * k));
                if (Body.EyeLight != null) Body.EyeLight.intensity = 0.7f + k * 1.4f;
            }

            // voice barks, positional
            barkT -= Time.deltaTime;
            if (barkT <= 0f && barks != null && barks.Length > 0 && Brain.Active && AudioBank.I != null)
            {
                AudioBank.I.Voice(barks[Random.Range(0, barks.Length)], 0.9f, transform.position + Vector3.up * 1.6f);
                barkT = 14f + Random.value * 16f;
            }
        }

        public void Bark(string clip) { if (AudioBank.I != null) AudioBank.I.Voice(clip, 1f, transform.position + Vector3.up * 1.6f); }
    }

    /// <summary>Turns the 3D scene into the abstract World that the AI core reasons about.</summary>
    public static class Perceiver
    {
        static readonly Collider[] buf = new Collider[8];
        public static readonly DinerMap Map = new DinerMap();

        public static void Fill(World w, Player p, Diner d, AnimatronicView[] views, float bootYaw, bool dark)
        {
            w.PlayerPos = p.Pos2; w.Facing = p.Face2; w.PlayerNode = Map.Nearest(p.Pos2);
            w.Moving = p.Moving; w.Sprinting = p.Sprinting; w.Hiding = p.Hidden ? p.HiddenIndex : -1;
            Vector3 pp = p.transform.position;
            w.InOffice = Mathf.Abs(pp.x) < 5f && pp.z < -1.4f;
            // under a table?
            int n = Physics.OverlapSphereNonAlloc(pp + Vector3.up * 0.4f, 0.2f, buf, ~0, QueryTriggerInteraction.Collide);
            bool under = false; for (int i = 0; i < n; i++) if (buf[i].name == "TableHide") under = true;
            w.UnderTable = under && p.Crouching;
            if (dark) { float dy = Mathf.Abs(Mathf.DeltaAngle(p.Yaw, bootYaw)); w.LookedBehind = dy > 120f; }
            Vector3 eye = p.Eye; Vector3 fwd = p.Cam.transform.forward;
            for (int i = 0; i < views.Length; i++)
            {
                var v = views[i]; if (v == null) continue; int id = (int)v.Id;
                w.Seen[id] = false; w.Sees[id] = false;
                if (!v.Brain.Visible) continue;
                if (id < 3 && v.Brain.State == BState.OnStage && d.Curtains[id].Target < 0.5f) continue;   // hidden behind a closed curtain
                Vector3 head = v.transform.position + Vector3.up * (v.Id == Who.Falcon ? 2.5f : 1.8f);
                Vector3 to = head - eye; float dist = to.magnitude; if (dist < 0.1f) { w.Seen[id] = true; continue; }
                float ang = Vector3.Angle(fwd, to);
                bool los = !Physics.Linecast(eye, head, ~(1 << 2), QueryTriggerInteraction.Ignore);
                if (ang < p.Cam.fieldOfView * 0.62f && los && dist < 60f) w.Seen[id] = true;
                if (v.Id == Who.Falcon && w.Seen[id] && ang < 9f && dist < 40f) w.EyeContact = true;
                // can it see you? line of sight, within a cone in front of it, close enough (a lit flashlight announces you)
                Vector3 back = eye - head; float vang = Vector3.Angle(v.transform.forward, back);
                float range = p.Flash.enabled ? 22f : 13f; if (w.UnderTable && dist > 3f) range = 0f;
                if (los && back.magnitude < range && (vang < 70f || back.magnitude < 4f)) w.Sees[id] = true;
            }
        }
    }
}
