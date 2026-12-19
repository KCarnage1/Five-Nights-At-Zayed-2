using UnityEngine;
using Fnaz.Core;

namespace Fnaz.Game
{
    /// <summary>
    /// Builds the animatronic bodies from primitives and wires up their skeletons.
    /// All designs are original to this game: the FNAZ cast with Zayed's photo faces.
    /// </summary>
    public static class Characters
    {
        public sealed class Built
        {
            public GameObject Root; public Skeleton Sk; public RigAnimator Anim;
            public Renderer[] Eyes; public Light EyeLight; public Transform FaceQuad;
            public Material EyeMat;
        }

        struct Spec
        {
            public float Hip, Torso, Neck, Upper, Lower, Thick, ArmUpper, ArmLower;
            public Color Body, Accent;
            public bool Spindly;
        }

        public static Texture2D Face(string name)
        {
            var t = Resources.Load<Texture2D>("Faces/" + name);
            if (t != null) return t;
            return MaskTexture(new Color(0.9f, 0.85f, 0.7f)); // never fail: fall back to a painted mask
        }

        /// <summary>Procedural mask face: used as a fallback and for the Falcon's painted grin.</summary>
        public static Texture2D MaskTexture(Color baseCol, bool grin = false)
        {
            const int N = 128; var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                Color c = baseCol; float u = x / (float)N, v = y / (float)N;
                // falcon "malar stripes": dark teardrop streaks running down from each eye
                float sL = Mathf.Clamp01(1f - (Mathf.Abs(u - 0.30f) * 14f + Mathf.Max(0f, v - 0.62f) * 3f + Mathf.Max(0f, 0.30f - v) * 6f));
                float sR = Mathf.Clamp01(1f - (Mathf.Abs(u - 0.70f) * 14f + Mathf.Max(0f, v - 0.62f) * 3f + Mathf.Max(0f, 0.30f - v) * 6f));
                c = Color.Lerp(c, new Color(0.18f, 0.11f, 0.07f), Mathf.Max(sL, sR) * 0.95f);
                if (grin)
                {
                    // wide curved grin with teeth ticks
                    float curve = 0.22f + 0.10f * (1f - Mathf.Pow((u - 0.5f) * 2f, 2f));
                    float d = Mathf.Abs(v - curve);
                    bool inMouth = u > 0.12f && u < 0.88f && v > curve - 0.065f && v < curve + 0.065f;
                    if (inMouth) c = new Color(0.04f, 0.02f, 0.03f);
                    if (inMouth && (x % 6 < 2)) c = new Color(0.92f, 0.9f, 0.82f);
                    if (d < 0.012f && u > 0.1f && u < 0.9f) c = Color.black;
                }
                tex.SetPixel(x, y, c);
            }
            tex.Apply(); tex.wrapMode = TextureWrapMode.Clamp; return tex;
        }

        // --------------------------------------------------------------------------------------------
        // ---- detailed Blender models (tools/models/build_models.py -> Assets/Resources/Models/<Name>.fbx) -------------------------------------
        /// <summary>
        /// Instantiates the modelled character and builds its Skeleton from the joint empties by name. The model is auto-oriented from its own
        /// skeleton (head above hips, face anchor in front), scaled to the design hip height and stood on the floor, so FBX axis settings do not matter.
        /// Returns null if the model or any joint is missing, in which case the caller falls back to the primitive character.
        /// </summary>
        static Built Model(string res, float hipHeight, Transform parent, Color rim)
        {
            var prefab = Resources.Load<GameObject>("Models/" + res); if (prefab == null) return null;
            var wrap = new GameObject(res); wrap.transform.SetParent(parent, false);
            var inst = Object.Instantiate(prefab, wrap.transform); inst.name = "Model";
            foreach (var c in inst.GetComponentsInChildren<Collider>()) Object.Destroy(c);
            var all = inst.GetComponentsInChildren<Transform>(true);
            System.Func<string, Transform> find = n => { foreach (var t in all) if (t.name == n) return t; return null; };
            string[] need = { "Hips", "Spine", "Neck", "Head", "ShoulderL", "ShoulderR", "ElbowL", "ElbowR", "HipL", "HipR", "KneeL", "KneeR" };
            foreach (var n in need) if (find(n) == null) { Object.Destroy(wrap); return null; }
            Transform hips = find("Hips"), head = find("Head"), face = find("FaceAnchor");
            Vector3 up = (head.position - hips.position).normalized; inst.transform.rotation = Quaternion.FromToRotation(up, Vector3.up) * inst.transform.rotation;
            if (face != null) { Vector3 f = Vector3.ProjectOnPlane(face.position - head.position, Vector3.up); if (f.sqrMagnitude > 1e-6f) inst.transform.rotation = Quaternion.FromToRotation(f.normalized, Vector3.forward) * inst.transform.rotation; }
            var rs = inst.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) { Object.Destroy(wrap); return null; }
            Bounds bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
            float h = hips.position.y - bb.min.y; if (h > 0.01f) inst.transform.localScale *= hipHeight / h;
            bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds); inst.transform.position += new Vector3(0f, -bb.min.y, 0f);
            var sk = new Skeleton { Root = wrap.transform, Hips = hips, Spine = find("Spine"), Neck = find("Neck"), Head = head, Jaw = find("Jaw"), ShoulderL = find("ShoulderL"), ShoulderR = find("ShoulderR"),
                ElbowL = find("ElbowL"), ElbowR = find("ElbowR"), HipL = find("HipL"), HipR = find("HipR"), KneeL = find("KneeL"), KneeR = find("KneeR"), Tail = find("Tail"), HipHeight = hipHeight };
            foreach (string side in new[] { "L", "R" }) for (int i = 0; i < 4; i++) { var a = find("Finger" + side + i + "A"); var b2 = find("Finger" + side + i + "B"); if (a != null) { sk.FingersA.Add(a); sk.FingersB.Add(b2); } }
            var built = new Built { Root = wrap, Sk = sk, FaceQuad = face };
            built.Anim = wrap.AddComponent<RigAnimator>(); built.Anim.Sk = sk;
            Skins.Animatronic(wrap, rim);
            foreach (var r in wrap.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials) if (m != null && m.name.Contains("Eye") && !m.name.Contains("EyeW")) { built.EyeMat = m; built.Eyes = new[] { r }; }
            if (built.EyeMat != null)
            {
                var el = new GameObject("EyeLight"); el.transform.SetParent(head, false); el.transform.localPosition = Vector3.zero;
                built.EyeLight = el.AddComponent<Light>(); built.EyeLight.type = LightType.Point; built.EyeLight.color = new Color(1f, 0.55f, 0.1f); built.EyeLight.range = 4f; built.EyeLight.intensity = 0.9f;
            }
            return built;
        }

        static Built Humanoid(string name, Spec s, Transform parent, Material body, Material accent)
        {
            var b = new Built(); var sk = new Skeleton { HipHeight = s.Hip };
            var root = new GameObject(name); root.transform.SetParent(parent, false); b.Root = root; sk.Root = root.transform;
            sk.Hips = Prim.Pivot("Hips", root.transform, new Vector3(0, s.Hip, 0));
            Prim.Cube("Pelvis", sk.Hips, Vector3.zero, new Vector3(s.Thick * 1.1f, s.Thick * 0.5f, s.Thick * 0.7f), accent);
            sk.Spine = Prim.Pivot("Spine", sk.Hips, new Vector3(0, s.Thick * 0.25f, 0));
            Prim.Cube("Torso", sk.Spine, new Vector3(0, s.Torso * 0.5f, 0), new Vector3(s.Thick * 1.25f, s.Torso, s.Thick * 0.75f), body);
            sk.Neck = Prim.Pivot("Neck", sk.Spine, new Vector3(0, s.Torso, 0));
            Prim.Cyl("NeckMesh", sk.Neck, new Vector3(0, s.Neck * 0.5f, 0), new Vector3(s.Thick * 0.28f, s.Neck * 0.5f, s.Thick * 0.28f), accent);
            sk.Head = Prim.Pivot("Head", sk.Neck, new Vector3(0, s.Neck, 0));

            float sx = s.Thick * 0.75f;
            sk.ShoulderL = Prim.Pivot("ShoulderL", sk.Spine, new Vector3(-sx, s.Torso * 0.92f, 0));
            sk.ShoulderR = Prim.Pivot("ShoulderR", sk.Spine, new Vector3(sx, s.Torso * 0.92f, 0));
            Limb(sk.ShoulderL, s.ArmUpper, s.Thick * 0.2f, accent, out sk.ElbowL, s.ArmLower, body);
            Limb(sk.ShoulderR, s.ArmUpper, s.Thick * 0.2f, accent, out sk.ElbowR, s.ArmLower, body);

            sk.HipL = Prim.Pivot("HipL", sk.Hips, new Vector3(-s.Thick * 0.38f, -s.Thick * 0.2f, 0));
            sk.HipR = Prim.Pivot("HipR", sk.Hips, new Vector3(s.Thick * 0.38f, -s.Thick * 0.2f, 0));
            Limb(sk.HipL, s.Upper, s.Thick * 0.24f, body, out sk.KneeL, s.Lower, accent);
            Limb(sk.HipR, s.Upper, s.Thick * 0.24f, body, out sk.KneeR, s.Lower, accent);

            b.Sk = sk; var anim = root.AddComponent<RigAnimator>(); anim.Sk = sk; anim.Spindly = s.Spindly; b.Anim = anim;
            return b;
        }

        /// <summary>A two-segment limb hanging from a pivot; returns the mid joint (elbow/knee).</summary>
        static void Limb(Transform joint, float upper, float r, Material m1, out Transform mid, float lower, Material m2)
        {
            Prim.Capsule("Upper", joint, new Vector3(0, -upper * 0.5f, 0), new Vector3(r * 2f, upper * 0.5f, r * 2f), m1);
            mid = Prim.Pivot("Mid", joint, new Vector3(0, -upper, 0));
            Prim.Capsule("Lower", mid, new Vector3(0, -lower * 0.5f, 0), new Vector3(r * 1.7f, lower * 0.5f, r * 1.7f), m2);
            Prim.Sphere("End", mid, new Vector3(0, -lower, 0), Vector3.one * r * 2f, m2);
        }

        static void FaceQuad(Built b, Transform head, string tex, Vector3 pos, Vector2 size)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad); q.name = "Face";
            Object.Destroy(q.GetComponent<Collider>());
            q.transform.SetParent(head, false); q.transform.localPosition = pos; q.transform.localScale = new Vector3(size.x, size.y, 1f);
            q.transform.localRotation = Quaternion.Euler(0, 180f, 0); // quads face -z; the head faces +z
            q.GetComponent<Renderer>().sharedMaterial = Mats.Tex(Face(tex));
            b.FaceQuad = q.transform;
        }

        // --- Zayed the Camel ----------------------------------------------------------------------
        public static Built Camel(Transform parent)
        {
            var model = Model("Camel", 0.95f, parent, new Color(0.9f, 0.7f, 0.45f)); if (model != null) { model.Anim.MaxHeadYaw = 80; return model; }
            var body = Mats.Lit(new Color(0.78f, 0.6f, 0.36f), 0.15f); var acc = Mats.Lit(new Color(0.45f, 0.32f, 0.18f), 0.1f);
            var b = Humanoid("Zayed", new Spec { Hip = 0.95f, Torso = 0.85f, Neck = 0.5f, Upper = 0.5f, Lower = 0.5f, Thick = 0.5f, ArmUpper = 0.42f, ArmLower = 0.42f, Body = Color.white, Accent = Color.white }, parent, body, acc);
            Prim.Sphere("Hump", b.Sk.Spine, new Vector3(0, 0.75f, -0.28f), new Vector3(0.45f, 0.5f, 0.45f), body);
            Prim.Sphere("HeadMesh", b.Sk.Head, new Vector3(0, 0.18f, 0.02f), new Vector3(0.46f, 0.42f, 0.44f), body);
            Prim.Cube("Snout", b.Sk.Head, new Vector3(0, 0.08f, 0.26f), new Vector3(0.26f, 0.2f, 0.26f), acc);
            Prim.Sphere("EarL", b.Sk.Head, new Vector3(-0.2f, 0.4f, 0), new Vector3(0.12f, 0.2f, 0.06f), acc);
            Prim.Sphere("EarR", b.Sk.Head, new Vector3(0.2f, 0.4f, 0), new Vector3(0.12f, 0.2f, 0.06f), acc);
            FaceQuad(b, b.Sk.Head, "zayed", new Vector3(0, 0.2f, 0.24f), new Vector2(0.4f, 0.4f));
            b.Anim.MaxHeadYaw = 80;
            return b;
        }

        // --- Bubbles the Cat ----------------------------------------------------------------------
        public static Built Cat(Transform parent)
        {
            var model = Model("Cat", 0.78f, parent, new Color(1f, 0.65f, 0.8f)); if (model != null) return model;
            var body = Mats.Lit(new Color(0.95f, 0.6f, 0.78f), 0.2f); var acc = Mats.Lit(new Color(0.98f, 0.93f, 0.95f), 0.2f);
            var b = Humanoid("Bubbles", new Spec { Hip = 0.78f, Torso = 0.7f, Neck = 0.35f, Upper = 0.42f, Lower = 0.4f, Thick = 0.46f, ArmUpper = 0.36f, ArmLower = 0.36f }, parent, body, acc);
            Prim.Sphere("HeadMesh", b.Sk.Head, new Vector3(0, 0.15f, 0), new Vector3(0.5f, 0.42f, 0.44f), body);
            Prim.Cyl("EarL", b.Sk.Head, new Vector3(-0.17f, 0.42f, 0), new Vector3(0.14f, 0.1f, 0.05f), body).transform.localRotation = Quaternion.Euler(0, 0, 14);
            Prim.Cyl("EarR", b.Sk.Head, new Vector3(0.17f, 0.42f, 0), new Vector3(0.14f, 0.1f, 0.05f), body).transform.localRotation = Quaternion.Euler(0, 0, -14);
            var tail = Prim.Pivot("Tail", b.Sk.Hips, new Vector3(0, 0, -0.2f)); b.Sk.Tail = tail;
            Prim.Capsule("TailMesh", tail, new Vector3(0, 0.0f, -0.35f), new Vector3(0.08f, 0.32f, 0.08f), acc).transform.localRotation = Quaternion.Euler(80, 0, 0);
            FaceQuad(b, b.Sk.Head, "bubbles", new Vector3(0, 0.16f, 0.225f), new Vector2(0.42f, 0.42f));
            return b;
        }

        // --- Taffy the Goat -----------------------------------------------------------------------
        public static Built Goat(Transform parent)
        {
            var model = Model("Goat", 0.88f, parent, new Color(0.95f, 0.9f, 0.8f)); if (model != null) return model;
            var body = Mats.Lit(new Color(0.92f, 0.88f, 0.78f), 0.1f); var acc = Mats.Lit(new Color(0.35f, 0.27f, 0.2f), 0.1f);
            var b = Humanoid("Taffy", new Spec { Hip = 0.88f, Torso = 0.8f, Neck = 0.4f, Upper = 0.46f, Lower = 0.46f, Thick = 0.52f, ArmUpper = 0.4f, ArmLower = 0.4f }, parent, body, acc);
            Prim.Sphere("HeadMesh", b.Sk.Head, new Vector3(0, 0.16f, 0), new Vector3(0.46f, 0.44f, 0.44f), body);
            Prim.Cyl("HornL", b.Sk.Head, new Vector3(-0.15f, 0.44f, -0.02f), new Vector3(0.06f, 0.14f, 0.06f), acc).transform.localRotation = Quaternion.Euler(-20, 0, 25);
            Prim.Cyl("HornR", b.Sk.Head, new Vector3(0.15f, 0.44f, -0.02f), new Vector3(0.06f, 0.14f, 0.06f), acc).transform.localRotation = Quaternion.Euler(-20, 0, -25);
            Prim.Cube("Beard", b.Sk.Head, new Vector3(0, -0.12f, 0.16f), new Vector3(0.08f, 0.16f, 0.06f), acc);
            FaceQuad(b, b.Sk.Head, "taffy", new Vector3(0, 0.17f, 0.225f), new Vector2(0.4f, 0.4f));
            return b;
        }

        // --- The Falcon (Night 5): tall, spindly, grinning --------------------------------------------
        public static Built Falcon(Transform parent)
        {
            var model = Model("Falcon", 1.35f, parent, new Color(1f, 0.55f, 0.15f)); if (model != null) { model.Anim.MaxHeadYaw = 100; model.Anim.Spindly = true; return model; }
            var body = Mats.Lit(new Color(0.2f, 0.13f, 0.08f), 0.3f, 0.1f);       // dark brown back feathers
            var cream = Mats.Lit(new Color(0.88f, 0.8f, 0.62f), 0.3f);            // barred cream underside
            var stripe = Mats.Lit(new Color(0.34f, 0.22f, 0.12f), 0.2f);
            var b = Humanoid("Falcon", new Spec { Hip = 1.35f, Torso = 0.8f, Neck = 0.45f, Upper = 0.75f, Lower = 0.8f, Thick = 0.36f, ArmUpper = 0.78f, ArmLower = 0.85f, Spindly = true }, parent, body, cream);
            // barred chest: cream bars across the dark breast, like a peregrine
            for (int i = 0; i < 5; i++) Prim.Cube("Bar" + i, b.Sk.Spine, new Vector3(0, 0.66f - i * 0.12f, 0.1f), new Vector3(0.4f, 0.04f, 0.2f), cream);
            // feather spikes along the forearms and a tail fan
            for (int i = 0; i < 4; i++)
            {
                Prim.Cube("FeatherL" + i, b.Sk.ElbowL, new Vector3(-0.05f, -0.2f - i * 0.17f, 0), new Vector3(0.015f, 0.2f, 0.12f), stripe).transform.localRotation = Quaternion.Euler(0, 0, 25);
                Prim.Cube("FeatherR" + i, b.Sk.ElbowR, new Vector3(0.05f, -0.2f - i * 0.17f, 0), new Vector3(0.015f, 0.2f, 0.12f), stripe).transform.localRotation = Quaternion.Euler(0, 0, -25);
            }
            var tail = Prim.Pivot("Tail", b.Sk.Hips, new Vector3(0, -0.1f, -0.15f)); b.Sk.Tail = tail;
            for (int i = -2; i <= 2; i++) Prim.Cube("TailF" + i, tail, new Vector3(i * 0.07f, -0.15f, -0.1f), new Vector3(0.05f, 0.5f, 0.015f), stripe).transform.localRotation = Quaternion.Euler(20, i * 9f, 0);
            // white mask head
            var mask = Mats.Lit(new Color(0.9f, 0.82f, 0.64f), 0.45f);
            Prim.Sphere("Mask", b.Sk.Head, new Vector3(0, 0.2f, 0), new Vector3(0.42f, 0.5f, 0.4f), mask);
            Prim.Cube("Brow", b.Sk.Head, new Vector3(0, 0.32f, 0.17f), new Vector3(0.34f, 0.035f, 0.05f), body);
            // painted cheek marks and grin on a face quad
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad); q.name = "Grin"; Object.Destroy(q.GetComponent<Collider>());
            q.transform.SetParent(b.Sk.Head, false); q.transform.localPosition = new Vector3(0, 0.15f, 0.185f);
            q.transform.localScale = new Vector3(0.36f, 0.36f, 1f); q.transform.localRotation = Quaternion.Euler(0, 180, 0);
            var gm = Mats.Tex(MaskTexture(new Color(0.9f, 0.82f, 0.64f), true), 0.5f); gm.EnableKeyword("_ALPHATEST_ON"); q.GetComponent<Renderer>().sharedMaterial = gm;
            b.FaceQuad = q.transform;
            // curved falcon beak: upper fixed, lower jaw hinged
            Prim.Cube("BeakUpper", b.Sk.Head, new Vector3(0, 0.1f, 0.22f), new Vector3(0.1f, 0.07f, 0.16f), stripe).transform.localRotation = Quaternion.Euler(20, 0, 0);
            b.Sk.Jaw = Prim.Pivot("Jaw", b.Sk.Head, new Vector3(0, 0.05f, 0.18f));
            Prim.Cube("BeakLower", b.Sk.Jaw, new Vector3(0, -0.02f, 0.04f), new Vector3(0.08f, 0.04f, 0.12f), stripe);
            // eyes: glowing, angry, tilted
            b.EyeMat = Mats.Emissive(new Color(1f, 0.55f, 0.08f), 3f);
            var eyes = new Renderer[2];
            for (int i = 0; i < 2; i++)
            {
                float sgn = i == 0 ? -1f : 1f;
                var e = Prim.Cube("Eye" + i, b.Sk.Head, new Vector3(sgn * 0.11f, 0.26f, 0.185f), new Vector3(0.1f, 0.04f, 0.02f), b.EyeMat);
                e.transform.localRotation = Quaternion.Euler(0, 0, -sgn * 22f); eyes[i] = e.GetComponent<Renderer>();
            }
            b.Eyes = eyes;
            var el = new GameObject("EyeLight"); el.transform.SetParent(b.Sk.Head, false); el.transform.localPosition = new Vector3(0, 0.26f, 0.3f);
            b.EyeLight = el.AddComponent<Light>(); b.EyeLight.type = LightType.Point; b.EyeLight.color = new Color(1f, 0.55f, 0.1f); b.EyeLight.range = 4f; b.EyeLight.intensity = 0.9f;
            b.Anim.MaxHeadYaw = 100;
            return b;
        }

        // --- Golden Abdulla (ending) -----------------------------------------------------------------
        public static Built Golden(Transform parent)
        {
            var gold = Mats.Lit(new Color(0.95f, 0.78f, 0.2f), 0.7f, 0.8f); var dark = Mats.Lit(new Color(0.4f, 0.3f, 0.05f), 0.3f);
            var b = Humanoid("Golden", new Spec { Hip = 0.95f, Torso = 0.85f, Neck = 0.4f, Upper = 0.5f, Lower = 0.5f, Thick = 0.5f, ArmUpper = 0.42f, ArmLower = 0.42f }, parent, gold, dark);
            Prim.Sphere("HeadMesh", b.Sk.Head, new Vector3(0, 0.16f, 0), new Vector3(0.48f, 0.46f, 0.44f), gold);
            FaceQuad(b, b.Sk.Head, "golden", new Vector3(0, 0.17f, 0.225f), new Vector2(0.42f, 0.42f));
            return b;
        }
    }
}
