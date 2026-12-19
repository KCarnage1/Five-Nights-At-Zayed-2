using UnityEngine;

namespace Fnaz.Game
{
    /// <summary>Full-screen look (Built-in Render Pipeline): attach to any camera. Fear (0..1) pushes aberration and vignette.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class PostFx : MonoBehaviour
    {
        public float Fear, Vignette = 0.42f, Grain = 0.075f, Aberration = 0.0028f, Scanlines = 0.055f, Bloom = 0.55f, Saturation = 0.9f, Contrast = 1.08f, Exposure = 1.0f;
        public Color ShadowTint = new Color(0.12f, 0.22f, 0.55f), HighlightTint = new Color(1f, 0.82f, 0.62f);
        Material mat; static Shader shader;

        public static PostFx Attach(Camera cam)
        {
            var p = cam.GetComponent<PostFx>(); if (p == null) p = cam.gameObject.AddComponent<PostFx>(); return p;
        }

        void OnEnable()
        {
            if (shader == null) shader = Resources.Load<Shader>("Shaders/FnazPostFX");
            if (shader != null && shader.isSupported && mat == null) mat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }
        void OnDisable() { if (mat != null) { Destroy(mat); mat = null; } }

        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            if (mat == null) { Graphics.Blit(src, dst); return; }
            mat.SetFloat("_Vignette", Vignette); mat.SetFloat("_Grain", Grain); mat.SetFloat("_Aberration", Aberration); mat.SetFloat("_Scan", Scanlines);
            mat.SetFloat("_Bloom", Bloom); mat.SetFloat("_Saturation", Saturation); mat.SetFloat("_Contrast", Contrast); mat.SetFloat("_Exposure", Exposure);
            mat.SetFloat("_Fear", Mathf.Clamp01(Fear)); mat.SetFloat("_GrainTime", Time.time * 37.0f % 1000f);
            mat.SetColor("_ShadowTint", ShadowTint); mat.SetColor("_HighlightTint", HighlightTint);
            Graphics.Blit(src, dst, mat);
        }
    }

    /// <summary>Swaps the materials of a loaded model onto the game's own shaders, keeping each material's colour and textures.</summary>
    public static class Skins
    {
        static Shader animatronic, velvet;
        public static void Animatronic(GameObject root, Color rim, float fuzz = 0.3f)
        {
            if (animatronic == null) animatronic = Resources.Load<Shader>("Shaders/FnazAnimatronic"); if (animatronic == null || !animatronic.isSupported) return;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.materials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var old = mats[i]; if (old == null || old.shader == null || old.shader.name == "Fnaz/Animatronic") continue;
                    bool emissive = old.HasProperty("_EmissionColor") && old.GetColor("_EmissionColor").maxColorComponent > 0.1f;
                    bool isFace = r.name.StartsWith("Face");
                    var m = new Material(animatronic) { name = old.name };
                    if (old.HasProperty("_Color")) m.SetColor("_Color", old.color); if (old.mainTexture != null) m.mainTexture = old.mainTexture;
                    m.SetColor("_RimColor", rim); m.SetFloat("_Fuzz", isFace ? 0f : fuzz); m.SetFloat("_Wear", isFace ? 0f : 0.25f);
                    if (emissive) m.SetColor("_EmissionColor", old.GetColor("_EmissionColor"));
                    else if (old.name.Contains("Eye") && !old.name.Contains("EyeW") && old.HasProperty("_Color")) m.SetColor("_EmissionColor", old.color * 4f);
                    mats[i] = m;
                }
                r.materials = mats;
            }
        }
        public static void Velvet(GameObject root)
        {
            if (velvet == null) velvet = Resources.Load<Shader>("Shaders/FnazVelvet"); if (velvet == null || !velvet.isSupported) return;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.materials; for (int i = 0; i < mats.Length; i++) { var old = mats[i]; var m = new Material(velvet) { name = old.name }; if (old.mainTexture != null) m.mainTexture = old.mainTexture; mats[i] = m; }
                r.materials = mats;
            }
        }
    }
}
