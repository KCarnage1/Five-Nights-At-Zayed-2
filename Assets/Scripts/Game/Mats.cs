using UnityEngine;

namespace Fnaz.Game
{
    /// <summary>Material factory with a shader fallback chain so builds never render pink.</summary>
    public static class Mats
    {
        static Shader lit, unlit, unlitTex;
        static Shader Find(params string[] names)
        {
            foreach (string n in names) { Shader s = Shader.Find(n); if (s != null && s.isSupported) return s; }
            return Shader.Find("Sprites/Default");
        }

        public static Material Lit(Color c, float smooth = 0.25f, float metal = 0f)
        {
            if (lit == null) lit = Find("Standard", "Legacy Shaders/Diffuse", "Diffuse");
            var m = new Material(lit) { color = c };
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            return m;
        }

        public static Material Emissive(Color c, float intensity = 2f)
        {
            Material m = Lit(c * 0.2f, 0.1f);
            if (m.HasProperty("_EmissionColor")) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * intensity); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; }
            else m.color = c;
            return m;
        }

        public static Material Unlit(Color c)
        {
            if (unlit == null) unlit = Find("Unlit/Color", "Legacy Shaders/Diffuse", "Sprites/Default");
            return new Material(unlit) { color = c };
        }

        /// <summary>Textured surface that still reacts a little to light (faces stay readable in the dark).</summary>
        public static Material Tex(Texture tex, float glow = 0.35f)
        {
            if (unlitTex == null) unlitTex = Find("Unlit/Texture", "Legacy Shaders/Diffuse", "Sprites/Default");
            var m = new Material(unlitTex) { mainTexture = tex };
            m.color = Color.Lerp(Color.black, Color.white, Mathf.Clamp01(0.55f + glow));
            return m;
        }

        public static Material Transparent(Color c)
        {
            Shader s = Find("Sprites/Default", "Unlit/Transparent");
            return new Material(s) { color = c };
        }
    }

    /// <summary>Small helpers for building scenes from primitives.</summary>
    public static class Prim
    {
        public static GameObject Make(PrimitiveType t, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collider = false)
        {
            GameObject g = GameObject.CreatePrimitive(t);
            g.name = name; g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localScale = scale;
            if (mat != null) g.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider) { var c = g.GetComponent<Collider>(); if (c != null) Object.Destroy(c); }
            return g;
        }
        public static GameObject Cube(string n, Transform p, Vector3 pos, Vector3 size, Material m, bool col = false) { return Make(PrimitiveType.Cube, n, p, pos, size, m, col); }
        public static GameObject Sphere(string n, Transform p, Vector3 pos, Vector3 size, Material m) { return Make(PrimitiveType.Sphere, n, p, pos, size, m, false); }
        public static GameObject Cyl(string n, Transform p, Vector3 pos, Vector3 size, Material m, bool col = false) { return Make(PrimitiveType.Cylinder, n, p, pos, size, m, col); }
        public static GameObject Capsule(string n, Transform p, Vector3 pos, Vector3 size, Material m) { return Make(PrimitiveType.Capsule, n, p, pos, size, m, false); }
        public static Transform Pivot(string n, Transform parent, Vector3 pos) { var g = new GameObject(n); g.transform.SetParent(parent, false); g.transform.localPosition = pos; return g.transform; }
    }
}
