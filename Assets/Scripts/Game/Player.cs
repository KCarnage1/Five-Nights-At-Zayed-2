using UnityEngine;
using Fnaz.Core;

namespace Fnaz.Game
{
    /// <summary>First-person controller: walk, sprint (stamina), crouch, flashlight with battery, interaction raycast.</summary>
    public sealed class Player : MonoBehaviour
    {
        public Camera Cam; public Light Flash; public CharacterController Cc;
        public float Stamina = 100f, Yaw, Pitch;
        public bool Frozen, Sprinting, Crouching, Moving, ExhaustedLock;
        public bool Hidden; public int HiddenIndex = -1; public Vector3 HideReturn;
        public float Sensitivity = 2.2f;
        public float Walk = 3.2f, Run = 5.6f, Crouch = 1.6f;
        public Interactable Looking;
        public int Batteries, Glasses;
        public System.Action<Vector3> OnFootstep;

        Spring bob, fov, height; float bobT, stepT, flashDip;
        Vector3 velocity; float regenDelay;
        public static Player Create(Vector3 pos)
        {
            var g = new GameObject("Player"); g.transform.position = pos; g.layer = 2;
            var p = g.AddComponent<Player>();
            p.Cc = g.AddComponent<CharacterController>(); p.Cc.height = 1.75f; p.Cc.radius = 0.32f; p.Cc.center = new Vector3(0, 0.88f, 0); p.Cc.stepOffset = 0.3f;
            var cg = new GameObject("Camera"); cg.transform.SetParent(g.transform, false); cg.transform.localPosition = new Vector3(0, 1.62f, 0);
            p.Cam = cg.AddComponent<Camera>(); p.Cam.nearClipPlane = 0.08f; p.Cam.farClipPlane = 80f; p.Cam.fieldOfView = 72f;
            p.Cam.clearFlags = CameraClearFlags.SolidColor; p.Cam.backgroundColor = Color.black; cg.tag = "MainCamera"; cg.AddComponent<AudioListener>();
            var fg = new GameObject("Flashlight"); fg.transform.SetParent(cg.transform, false); fg.transform.localPosition = new Vector3(0.12f, -0.1f, 0.1f);
            p.Flash = fg.AddComponent<Light>(); p.Flash.type = LightType.Spot; p.Flash.spotAngle = 55; p.Flash.range = 20; p.Flash.intensity = 2.6f; p.Flash.color = new Color(1f, 0.96f, 0.85f);
            p.Flash.shadows = LightShadows.Soft; p.Flash.enabled = false;
            p.fov.Snap(72f); p.height.Snap(1.62f);
            return p;
        }

        public void Look(float dx, float dy)
        {
            if (Frozen) return;
            Yaw += dx * Sensitivity; Pitch = Mathf.Clamp(Pitch - dy * Sensitivity, -85f, 85f);
            transform.rotation = Quaternion.Euler(0, Yaw, 0); Cam.transform.localRotation = Quaternion.Euler(Pitch, 0, 0);
        }

        public void Step(float dt, Vector2 move, bool sprintHeld, bool crouchHeld, float shake)
        {
            Crouching = crouchHeld && !Hidden;
            bool want = sprintHeld && move.sqrMagnitude > 0.01f && !Crouching && !ExhaustedLock && !Frozen && !Hidden;
            Sprinting = want && Stamina > 0f;
            if (Sprinting) { Stamina = Mathf.Max(0f, Stamina - 22f * dt); regenDelay = 1.6f; if (Stamina <= 0f) ExhaustedLock = true; }
            else { regenDelay -= dt; if (regenDelay <= 0f) Stamina = Mathf.Min(100f, Stamina + 11f * dt); if (ExhaustedLock && Stamina > 35f) ExhaustedLock = false; }

            float speed = Crouching ? Crouch : (Sprinting ? Run : Walk);
            Vector3 dir = (transform.right * move.x + transform.forward * move.y); if (dir.sqrMagnitude > 1f) dir.Normalize();
            Moving = dir.sqrMagnitude > 0.01f && !Frozen && !Hidden;
            if (!Frozen && !Hidden) Cc.Move((dir * speed + Vector3.down * 4f) * dt);

            // head: bob, crouch, fov kick, shake
            height.Step(Crouching || Hidden ? 1.0f : 1.62f, 7f, 1f, dt);
            fov.Step(Sprinting ? 82f : 72f, 5f, 1f, dt); Cam.fieldOfView = fov.Value;
            if (Moving) { bobT += dt * (Sprinting ? 12f : (Crouching ? 6f : 8f)); stepT -= dt * speed; if (stepT <= 0f) { stepT = 1.9f; if (OnFootstep != null) OnFootstep(transform.position); } }
            float bobAmt = Moving ? (Sprinting ? 0.07f : 0.035f) : 0.004f;
            float by = Mathf.Sin(bobT) * bobAmt, bx = Mathf.Cos(bobT * 0.5f) * bobAmt * 0.6f;
            float sx = (Mathf.PerlinNoise(Time.time * 25f, 1f) - 0.5f) * shake * 0.06f, sy = (Mathf.PerlinNoise(2f, Time.time * 25f) - 0.5f) * shake * 0.06f;
            Cam.transform.localPosition = new Vector3(bx + sx, height.Value + by + sy, 0f);
            Cam.transform.localRotation = Quaternion.Euler(Pitch + sy * 40f, 0f, sx * 40f + (Sprinting ? Mathf.Sin(bobT * 0.5f) * 0.8f : 0f));
            Cc.height = Crouching ? 1.1f : 1.75f; Cc.center = new Vector3(0, Cc.height / 2f, 0);
            // flashlight lags behind the view a touch
            Flash.transform.localRotation = Quaternion.Slerp(Flash.transform.localRotation, Quaternion.identity, 1f - Mathf.Exp(-12f * dt));
        }

        public void Nudge(float dx, float dy) { if (Flash != null) Flash.transform.localRotation *= Quaternion.Euler(dy, dx, 0); }

        public void SetFlash(bool on, float battery01)
        {
            Flash.enabled = on && battery01 > 0f;
            if (Flash.enabled) Flash.intensity = 2.6f * (battery01 < 0.2f ? Mathf.Lerp(0.2f, 1f, battery01 / 0.2f) * (Random.value > 0.1f ? 1f : 0.2f) : 1f);
        }

        /// <summary>Raycast from the screen centre for interactables within 2.6 m.</summary>
        public Interactable Probe()
        {
            Looking = null;
            if (Frozen) return null;
            // nearest interactable along the ray; trigger volumes without an Interactable (table hide zones) never block it
            var hits = Physics.RaycastAll(Cam.transform.position, Cam.transform.forward, 2.8f, ~(1 << 2), QueryTriggerInteraction.Collide);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var h in hits)
            {
                var ia = h.collider.GetComponentInParent<Interactable>();
                if (ia != null && !ia.Taken) { Looking = ia; break; }
                if (!h.collider.isTrigger) break;       // a solid wall or prop is in the way
            }
            return Looking;
        }

        public V2 Pos2 { get { return new V2(transform.position.x, transform.position.z); } }
        public V2 Face2 { get { Vector3 f = Cam.transform.forward; return new V2(f.x, f.z).Normalized; } }
        public Vector3 Eye { get { return Cam.transform.position; } }
    }
}
