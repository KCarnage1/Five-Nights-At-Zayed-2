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
        Transform viewModel; Material shaftMat; GameObject shaft; ParticleSystem dust; Spring swayX, swayY, dipY, tilt; float swapT = -1f; Vector3 vmBase = new Vector3(0.2f, -0.2f, 0.42f);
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
            p.Flash.cookie = MakeCookie(256); p.BuildBeam(fg.transform); p.AttachViewModel(cg.transform);
            p.fov.Snap(72f); p.height.Snap(1.62f);
            return p;
        }

        // ---- flashlight: lens cookie, volumetric cone, dust, and the model in your hand ----------------------------------------------------
        static Texture2D MakeCookie(int n)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float dx = (x + .5f) / n * 2f - 1f, dy = (y + .5f) / n * 2f - 1f; float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.SmoothStep(1f, 0.72f, r);                                   // soft edge
                a *= 0.82f + 0.18f * Mathf.Cos(r * 22f);                                    // faint lens rings
                a *= 0.9f + 0.1f * Mathf.PerlinNoise(x * 0.09f, y * 0.09f);                // dirt on the glass
                a *= 1f - 0.5f * Mathf.Exp(-r * r * 40f) * 0f;                              // (hot spot left to the light itself)
                t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(a)));
            }
            t.Apply(); return t;
        }

        void BuildBeam(Transform lightT)
        {
            var sh = Resources.Load<Shader>("Shaders/FnazLightShaft"); if (sh == null || !sh.isSupported) return;
            shaft = new GameObject("BeamShaft"); shaft.transform.SetParent(lightT, false);
            const int seg = 28; float len = 14f, rad = len * Mathf.Tan(Flash.spotAngle * 0.5f * Mathf.Deg2Rad) * 0.9f;
            var verts = new Vector3[seg * 2 + 1]; var uv = new Vector2[seg * 2 + 1]; var tris = new int[seg * 3 * 2 + seg * 3];
            verts[0] = Vector3.zero; uv[0] = new Vector2(0, 0); int ti = 0;
            for (int i = 0; i < seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f; verts[1 + i] = new Vector3(Mathf.Cos(a) * 0.01f, Mathf.Sin(a) * 0.01f, 0.05f); uv[1 + i] = new Vector2(i / (float)seg, 0.02f);
                verts[1 + seg + i] = new Vector3(Mathf.Cos(a) * rad, Mathf.Sin(a) * rad, len); uv[1 + seg + i] = new Vector2(i / (float)seg, 1f);
            }
            for (int i = 0; i < seg; i++) { int a = 1 + i, b = 1 + (i + 1) % seg, c = 1 + seg + i, d = 1 + seg + (i + 1) % seg; tris[ti++] = a; tris[ti++] = c; tris[ti++] = b; tris[ti++] = b; tris[ti++] = c; tris[ti++] = d; }
            var mesh = new Mesh { vertices = verts, uv = uv, triangles = tris }; mesh.RecalculateBounds();
            shaft.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = shaft.AddComponent<MeshRenderer>(); shaftMat = new Material(sh); mr.sharedMaterial = shaftMat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            shaft.SetActive(false);
            // dust hanging in the air in front of you, lit only where the beam reaches
            var dg = new GameObject("Dust"); dg.transform.SetParent(Cam.transform, false); dg.transform.localPosition = new Vector3(0, 0, 5f);
            dust = dg.AddComponent<ParticleSystem>(); var m = dust.main; m.loop = true; m.startLifetime = 7f; m.startSpeed = 0.03f; m.startSize = 0.014f; m.maxParticles = 160; m.simulationSpace = ParticleSystemSimulationSpace.World; m.startColor = new Color(1f, 0.95f, 0.8f, 0.5f);
            var em = dust.emission; em.rateOverTime = 26f; var sp = dust.shape; sp.shapeType = ParticleSystemShapeType.Box; sp.scale = new Vector3(6f, 3.4f, 9f);
            dg.GetComponent<ParticleSystemRenderer>().material = Mats.Transparent(Color.white); dust.Stop(); dust.Clear();
        }

        void AttachViewModel(Transform camT)
        {
            var prefab = Resources.Load<GameObject>("Models/Props/ph_vintage_flashlight"); if (prefab == null) return;
            var g = Object.Instantiate(prefab, camT); g.name = "FlashlightModel"; foreach (var c in g.GetComponentsInChildren<Collider>()) Destroy(c);
            viewModel = g.transform; viewModel.localPosition = vmBase; viewModel.localRotation = Quaternion.identity; viewModel.localScale = Vector3.one * 1.4f;
            // make sure the lens end points away from you: find a lens-like part and compare it to the model's middle
            var rs = g.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) return; Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            foreach (var r in rs) foreach (var m in r.sharedMaterials) if (m != null && (m.name.ToLower().Contains("glass") || m.name.ToLower().Contains("lens") || m.name.ToLower().Contains("bulb")))
            { float side = Vector3.Dot(r.bounds.center - b.center, camT.forward); if (side < 0f) viewModel.localRotation = Quaternion.Euler(0, 180f, 0); }
            foreach (var r in rs) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.gameObject.layer = 2; }
        }

        public void PlaySwap() { swapT = 0f; }

        /// <summary>Flashlight in hand: it lags behind your look, bobs as you walk, tilts when you sprint and dips while you swap batteries. Call once per frame.</summary>
        public void Viewmodel(float dt, float lookDx, float lookDy, bool flashOn, float battery01)
        {
            if (viewModel != null)
            {
                bool show = !Frozen && !Hidden; viewModel.gameObject.SetActive(show);
                swayX.Step(-lookDx * 0.02f, 7f, 0.7f, dt); swayY.Step(-lookDy * 0.02f, 7f, 0.7f, dt);
                float walk = Moving ? (Sprinting ? 1.6f : 1f) : 0f; float bt = bobT * 0.5f;
                tilt.Step(Sprinting ? 14f : 0f, 6f, 0.8f, dt);
                float dip = 0f; if (swapT >= 0f) { swapT += dt; dip = Mathf.Sin(Mathf.Clamp01(swapT / 0.9f) * Mathf.PI) * 0.35f; if (swapT > 0.9f) swapT = -1f; }
                dipY.Step(dip, 12f, 0.8f, dt);
                viewModel.localPosition = vmBase + new Vector3(swayX.Value + Mathf.Cos(bt) * 0.012f * walk, swayY.Value + Mathf.Abs(Mathf.Sin(bt)) * 0.015f * walk - dipY.Value, (Sprinting ? -0.05f : 0f));
                viewModel.localRotation = Quaternion.Euler(-swayY.Value * 60f + dipY.Value * 80f, swayX.Value * 60f + (viewModel.localRotation.eulerAngles.y > 90f ? 180f : 0f), tilt.Value * 0.4f);
            }
            if (shaft != null)
            {
                shaft.SetActive(flashOn && !Frozen && !Hidden);
                if (shaftMat != null) { float flick = battery01 < 0.2f ? (Random.value > 0.12f ? 1f : 0.2f) : 1f; shaftMat.SetFloat("_Intensity", 0.07f * Mathf.Clamp01(battery01 * 2f) * flick); shaftMat.SetFloat("_Scroll", Time.time * 0.6f); }
            }
            if (dust != null) { if (flashOn && !dust.isPlaying) dust.Play(); else if (!flashOn && dust.isPlaying) dust.Stop(); }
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
