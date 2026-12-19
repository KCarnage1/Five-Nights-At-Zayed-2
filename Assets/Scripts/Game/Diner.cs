using System.Collections.Generic;
using UnityEngine;
using Fnaz.Core;

namespace Fnaz.Game
{
    /// <summary>Flickering light that reacts to power state and hour.</summary>
    public sealed class FlickerLight : MonoBehaviour
    {
        public Light L; public float Base = 1f, Flicker = 0.15f, Seed;
        public bool Dead; public float Dim = 1f;
        void Awake() { if (L == null) L = GetComponent<Light>(); Seed = Random.value * 50f; }
        void Update()
        {
            if (L == null) return;
            float n = Mathf.PerlinNoise(Time.time * 7f, Seed) - 0.5f;
            float buzz = Mathf.PerlinNoise(Time.time * 40f, Seed + 9f) > 0.93f ? 0.2f : 1f;
            L.intensity = Dead ? 0f : Base * Dim * (1f + n * Flicker * 2f) * buzz;
        }
    }

    /// <summary>A sliding double curtain that strains when the animatronic behind it pushes.</summary>
    public sealed class CurtainView : MonoBehaviour
    {
        public Transform[] Left, Right; public float Width = 6f;
        public float Open;            // 0 closed .. 1 open
        public float Strain;          // 0..1 (pressure), bulges and shakes the cloth
        public float Target; public float BulgeSign = -1f;
        Spring open; float t;
        Vector3[] baseL, baseR;
        public void Init() { baseL = new Vector3[Left.Length]; baseR = new Vector3[Right.Length]; for (int i = 0; i < Left.Length; i++) baseL[i] = Left[i].localPosition; for (int i = 0; i < Right.Length; i++) baseR[i] = Right[i].localPosition; open.Snap(Target); }
        void Update()
        {
            if (baseL == null) return;
            t += Time.deltaTime;
            Open = open.Step(Target, 1.6f, 0.6f, Time.deltaTime);   // under-damped = a little cloth bounce
            float shake = Strain > 0.5f ? (Strain - 0.5f) * 2f : 0f;
            for (int i = 0; i < Left.Length; i++) Place(Left[i], baseL[i], -1f, i, Left.Length, shake);
            for (int i = 0; i < Right.Length; i++) Place(Right[i], baseR[i], 1f, i, Right.Length, shake);
        }
        void Place(Transform s, Vector3 b, float side, int i, int n, float shake)
        {
            float k = (i + 1f) / n;                            // slats near the middle bunch up when opening
            float slide = Open * (Width * 0.5f - 0.1f) * (1f - 0.55f * (1f - k));
            float ripple = Mathf.Sin(t * 1.3f + i * 0.9f) * 0.02f;
            float bulge = Strain * 0.25f * Mathf.Sin(Mathf.PI * (i + 0.5f) / n) + shake * (Mathf.PerlinNoise(t * 20f, i) - 0.5f) * 0.12f;
            s.localPosition = b + new Vector3(side * slide + ripple, 0f, BulgeSign * bulge);
            s.localScale = new Vector3(s.localScale.x, s.localScale.y, 1f);
        }
    }

    public enum Lighting { Lit, Emergency, Out }

    /// <summary>The sliding office door.</summary>
    public sealed class DoorView : MonoBehaviour
    {
        public Transform Panel; public bool Closed; public float Height = 3f;
        Spring y; Vector3 basePos;
        void Start() { basePos = Panel.localPosition; y.Snap(Closed ? 0f : 1f); }
        void Update()
        {
            float target = Closed ? 0f : 1f;
            float prev = y.Value;
            y.Step(target, 3.2f, 0.9f, Time.deltaTime);
            Panel.localPosition = basePos + new Vector3(0f, y.Value * (Height - 0.1f), 0f);
        }
    }

    /// <summary>The wall vent: the grate swings open on its top hinge, with something glowing inside.</summary>
    public sealed class VentView : MonoBehaviour
    {
        public Transform Grate; public Light Glow; public bool IsOpen; Spring angle;
        public void Open() { IsOpen = true; } public void Close() { IsOpen = false; }
        void Update()
        {
            if (Grate == null) return; angle.Step(IsOpen ? -88f : 0f, 3.0f, 0.45f, Time.deltaTime);   // under-damped: it clangs and rattles
            Grate.localRotation = Quaternion.Euler(angle.Value, 0f, 0f);
            if (Glow != null) { Glow.enabled = IsOpen; Glow.intensity = IsOpen ? 2.5f * (Mathf.PerlinNoise(Time.time * 9f, 3f) > 0.2f ? 1f : 0.1f) : 0f; }
        }
    }

    /// <summary>Marker for interactable things in the world. The player looks at them and presses E.</summary>
    public sealed class Interactable : MonoBehaviour
    {
        public string Kind;       // "curtain", "locker", "monitor", "door", "phone", "generator", "breaker", "battery", "glass", "exit"
        public int Index;
        public string Prompt;
        public bool Hold;         // needs holding E
        public bool Taken;        // pickups
    }

    /// <summary>Builds the whole diner, office, stages, lockers and Night 5 props from primitives.</summary>
    public sealed class Diner : MonoBehaviour
    {
        public Transform Root;
        public CurtainView[] Curtains = new CurtainView[3];
        public DoorView Door;
        public readonly List<Light> Bulbs = new List<Light>();
        public readonly List<FlickerLight> Flickers = new List<FlickerLight>();
        public readonly List<Interactable> Pickups = new List<Interactable>();
        public readonly List<Transform> Tables = new List<Transform>();
        public readonly List<Transform> Lockers = new List<Transform>();
        public readonly List<GameObject> Barricades = new List<GameObject>();
        public Transform StagePosA, StagePosB, StagePosC, DeskSpot, MonitorScreen, GeneratorPanel, BreakerPanel, ExitDoor, PhoneSpot;
        public Light OfficeLamp, GeneratorLight, BreakerLight;
        public Renderer MonitorRenderer; public VentView Vent;
        /// <summary>Modelled props from Resources/Models/Props (made by tools/models/build_env.py). Falls back to plain shapes when missing.</summary>
        public static bool UseModels = true;
        public readonly List<Light> Emergency = new List<Light>(); float powerUpT = -1f;
        public readonly Dictionary<string, Transform> CamSpots = new Dictionary<string, Transform>();
        public const float Wall = 3.4f;

        Material floorM, wallM, woodM, darkM, redM, clothM, metalM, boothM;
        DinerMap map = new DinerMap();

        static GameObject Prefab(string n) { return UseModels ? Resources.Load<GameObject>("Models/Props/" + n) : null; }
        GameObject Place(string n, Vector3 pos, float yaw, Transform parent = null, float scale = 1f)
        {
            var p = Prefab(n); if (p == null) return null;
            var g = Object.Instantiate(p, parent != null ? parent : Root); g.name = n; g.transform.localPosition = pos; g.transform.localRotation = Quaternion.Euler(0, yaw, 0); g.transform.localScale = Vector3.one * scale;
            foreach (var c in g.GetComponentsInChildren<Collider>()) Object.Destroy(c); return g;
        }
        /// <summary>CC0 props from Poly Haven (see docs/CREDITS.md), converted by tools/models/import_ph.py. Origin is the base centre.</summary>
        GameObject PH(string id, Vector3 pos, float yaw, float scale = 1f, Transform parent = null) { return Place("ph_" + id, pos, yaw, parent, scale); }
        static void HidePrimitive(GameObject g) { foreach (var r in g.GetComponents<Renderer>()) r.enabled = false; }

        public static Diner Build()
        {
            var g = new GameObject("Diner"); var d = g.AddComponent<Diner>(); d.Root = g.transform; d.Construct(); return d;
        }

        void Construct()
        {
            floorM = Mats.Lit(new Color(0.22f, 0.17f, 0.14f), 0.35f); wallM = Mats.Lit(new Color(0.32f, 0.25f, 0.2f), 0.05f);
            woodM = Mats.Lit(new Color(0.3f, 0.2f, 0.12f), 0.2f); darkM = Mats.Lit(new Color(0.08f, 0.08f, 0.09f), 0.3f);
            redM = Mats.Lit(new Color(0.42f, 0.05f, 0.07f), 0.1f); clothM = Mats.Lit(new Color(0.45f, 0.06f, 0.1f), 0.05f);
            metalM = Mats.Lit(new Color(0.35f, 0.37f, 0.4f), 0.6f, 0.7f); boothM = Mats.Lit(new Color(0.5f, 0.12f, 0.1f), 0.15f);

            Room(-14, 14, -1.5f, 17, "Main"); Room(-24, -14, 2, 12, "Kitchen"); Room(14, 24, 2, 12, "Storage");
            Room(17, 21, -9, 2, "Hall"); Room(-5, 5, -9, -1.5f, "Office");
            // Doorways (gaps in walls): dining<->kitchen, dining<->storage, storage<->hall, dining<->office
            BuildWalls();
            BuildStages(); BuildTables(); BuildOffice(); BuildKitchen(); BuildStorage(); BuildHall(); BuildDecor();
            BuildLockers(); BuildPickups(); BuildCamSpots(); BuildBarricades(); BuildEmergency();
            // the modelled architecture replaces the plain boxes visually; the boxes stay as invisible colliders
            if (Place("diner_shell", Vector3.zero, 0f) != null)
                foreach (var r in Root.GetComponentsInChildren<Renderer>())
                { string n = r.gameObject.name; if (n.EndsWith("Floor") || n.EndsWith("Ceiling") || n == "Wall" || n.Contains("Lintel")) r.enabled = false; }
        }

        // ---- shell --------------------------------------------------------------------------------
        void Room(float x0, float x1, float z0, float z1, string name)
        {
            float w = x1 - x0, l = z1 - z0; var c = new Vector3((x0 + x1) / 2f, 0f, (z0 + z1) / 2f);
            var f = Prim.Cube(name + "Floor", Root, c + new Vector3(0, -0.05f, 0), new Vector3(w, 0.1f, l), floorM, true);
            Prim.Cube(name + "Ceiling", Root, c + new Vector3(0, Wall + 0.05f, 0), new Vector3(w, 0.1f, l), darkM, false);
        }

        void WallSeg(Vector3 a, Vector3 b, float thick = 0.3f)
        {
            Vector3 mid = (a + b) / 2f; Vector3 d = b - a; float len = d.magnitude; if (len < 0.01f) return;
            var w = Prim.Cube("Wall", Root, mid + Vector3.up * Wall / 2f, new Vector3(Mathf.Abs(d.x) > Mathf.Abs(d.z) ? len : thick, Wall, Mathf.Abs(d.x) > Mathf.Abs(d.z) ? thick : len), wallM, true);
        }
        void WallZ(float z, float x0, float x1, float gapC = 999f, float gap = 0f)   // wall running along x at fixed z
        {
            if (gap <= 0f) { WallSeg(new Vector3(x0, 0, z), new Vector3(x1, 0, z)); return; }
            WallSeg(new Vector3(x0, 0, z), new Vector3(gapC - gap / 2f, 0, z)); WallSeg(new Vector3(gapC + gap / 2f, 0, z), new Vector3(x1, 0, z));
            Prim.Cube("Lintel", Root, new Vector3(gapC, Wall - 0.4f, z), new Vector3(gap, 0.8f, 0.3f), wallM, false);
        }
        void WallX(float x, float z0, float z1, float gapC = 999f, float gap = 0f)   // wall running along z at fixed x
        {
            if (gap <= 0f) { WallSeg(new Vector3(x, 0, z0), new Vector3(x, 0, z1)); return; }
            WallSeg(new Vector3(x, 0, z0), new Vector3(x, 0, gapC - gap / 2f)); WallSeg(new Vector3(x, 0, gapC + gap / 2f), new Vector3(x, 0, z1));
            Prim.Cube("Lintel", Root, new Vector3(x, Wall - 0.4f, gapC), new Vector3(0.3f, 0.8f, gap), wallM, false);
        }

        void BuildWalls()
        {
            // main room: north wall z=17, west x=-14 (door to kitchen at z=7), east x=14 (door to storage at z=7), south z=-1.5 (office door at x=0 handled separately)
            WallZ(17, -14, 14); WallX(-14, -1.5f, 17, 7, 3f); WallX(14, -1.5f, 17, 7, 3f);
            WallZ(-1.5f, -14, -2f); WallZ(-1.5f, 2f, 14);   // gap 4 m wide for the office doorway
            Prim.Cube("OfficeLintel", Root, new Vector3(0, Wall - 0.4f, -1.5f), new Vector3(4f, 0.8f, 0.3f), wallM, false);
            // kitchen
            WallZ(12, -24, -14); WallZ(2, -24, -14); WallX(-24, 2, 12);
            // storage: door south at x=19 into the hall
            WallZ(12, 14, 24); WallZ(2, 14, 24, 19, 3f); WallX(24, 2, 12);
            // hall + generator room
            WallX(17, -9, 2); WallX(21, -9, 2); WallZ(-9, 17, 21);
            // office
            WallX(-5, -9, -1.5f); WallX(5, -9, -1.5f); WallZ(-9, -5, 5);
        }

        // ---- stages & curtains ---------------------------------------------------------------------
        void BuildStages()
        {
            float[] xs = { -9f, 0f, 9f };
            for (int i = 0; i < 3; i++)
            {
                var stage = new GameObject("Stage" + i).transform; stage.SetParent(Root, false); stage.localPosition = new Vector3(xs[i], 0, 14.7f);
                bool stageModel = Place("stage", Vector3.zero, 180f, stage) != null;
                if (!stageModel) { Prim.Cube("Platform", stage, new Vector3(0, 0.25f, 0), new Vector3(6.2f, 0.5f, 4.4f), woodM, true); Prim.Cube("BackDrop", stage, new Vector3(0, 1.7f, 2.1f), new Vector3(6.2f, 3.2f, 0.2f), redM, false); }
                else Prim.Cube("PlatformCollider", stage, new Vector3(0, 0.25f, 0), new Vector3(6.2f, 0.5f, 4.4f), null, true).GetComponent<Renderer>().enabled = false;
                // stage lights
                var l = new GameObject("StageLight"); l.transform.SetParent(stage, false); l.transform.localPosition = new Vector3(0, 3f, -0.5f);
                var lt = l.AddComponent<Light>(); lt.type = LightType.Spot; lt.spotAngle = 70; lt.range = 9; lt.intensity = 1.2f; lt.color = new Color(1f, 0.6f, 0.4f);
                l.transform.rotation = Quaternion.Euler(80, 0, 0); var fl = l.AddComponent<FlickerLight>(); fl.L = lt; fl.Base = 1.2f; fl.Flicker = 0.25f; Flickers.Add(fl); Bulbs.Add(lt);
                // curtain: slats in two halves
                var cur = new GameObject("Curtain" + i).transform; cur.SetParent(stage, false); cur.localPosition = new Vector3(0, 0, -2.1f);
                int n = 9; var L = new Transform[n]; var R = new Transform[n]; float wdt = 6f / (2 * n);
                var curModel = Place("curtain", Vector3.zero, 180f, cur);
                if (curModel != null) { for (int k = 0; k < n; k++) { L[k] = curModel.transform.Find("SlatL" + k); R[k] = curModel.transform.Find("SlatR" + k); } }
                for (int k = 0; curModel == null && k < n; k++)
                {
                    float px = (k + 0.5f) * wdt;
                    L[k] = Prim.Cube("SlatL" + k, cur, new Vector3(-px, Wall / 2f + 0.4f, 0), new Vector3(wdt * 1.15f, Wall, 0.08f), clothM, false).transform;
                    R[k] = Prim.Cube("SlatR" + k, cur, new Vector3(px, Wall / 2f + 0.4f, 0), new Vector3(wdt * 1.15f, Wall, 0.08f), clothM, false).transform;
                }
                var cv = cur.gameObject.AddComponent<CurtainView>(); cv.Left = L; cv.Right = R; cv.Width = 6f; cv.Target = 1f; cv.BulgeSign = curModel != null ? 1f : -1f; cv.Init(); Curtains[i] = cv;
                // interaction volume in front
                var it = Prim.Cube("CurtainHit", stage, new Vector3(0, 1.6f, -2.7f), new Vector3(5.5f, 3f, 1.2f), null, false);
                it.GetComponent<Renderer>().enabled = false; var col = it.AddComponent<BoxCollider>(); col.isTrigger = true;
                var ia = it.AddComponent<Interactable>(); ia.Kind = "curtain"; ia.Index = i; ia.Prompt = "Close the curtain";
                if (i == 0) StagePosA = stage; else if (i == 1) StagePosB = stage; else StagePosC = stage;
            }
        }

        // ---- dining ----------------------------------------------------------------------------------
        void BuildTables()
        {
            var top = Mats.Lit(new Color(0.55f, 0.45f, 0.3f), 0.35f);
            Vector2[] ts = { new Vector2(-9, 9.5f), new Vector2(-3, 10.5f), new Vector2(4, 10), new Vector2(10, 9), new Vector2(-10, 4), new Vector2(-4, 4.5f), new Vector2(5, 5f), new Vector2(11, 4) };
            for (int i = 0; i < ts.Length; i++)
            {
                var t = new GameObject("Table" + i).transform; t.SetParent(Root, false); t.localPosition = new Vector3(ts[i].x, 0, ts[i].y);
                bool tableModel = Place("table", Vector3.zero, i * 37f, t) != null;
                if (!tableModel) { Prim.Cyl("Leg", t, new Vector3(0, 0.5f, 0), new Vector3(0.2f, 0.5f, 0.2f), metalM); Prim.Cyl("Top", t, new Vector3(0, 1.0f, 0), new Vector3(1.9f, 0.05f, 1.9f), top, true); }
                else Prim.Cyl("TopCollider", t, new Vector3(0, 0.95f, 0), new Vector3(1.9f, 0.05f, 1.9f), null, true).GetComponent<Renderer>().enabled = false;
                var hide = Prim.Cube("HideZone", t, new Vector3(0, 0.4f, 0), new Vector3(1.8f, 0.8f, 1.8f), null, false);
                hide.GetComponent<Renderer>().enabled = false; var bc = hide.AddComponent<BoxCollider>(); bc.isTrigger = true; hide.name = "TableHide";
                for (int c = 0; c < 4; c++)
                {
                    float a = c * 90f * Mathf.Deg2Rad + i;
                    { string chName = (i + c) % 2 == 0 ? "ph_dining_chair_02" : "ph_painted_wooden_chair_01"; var cm = Place(chName, new Vector3(Mathf.Sin(a) * 1.45f, 0f, Mathf.Cos(a) * 1.45f), a * Mathf.Rad2Deg + 180f, t); if (cm == null) cm = Place("chair", new Vector3(Mathf.Sin(a) * 1.45f, 0f, Mathf.Cos(a) * 1.45f), a * Mathf.Rad2Deg + 180f, t); if (cm != null) continue; }
                    var ch = Prim.Cube("Chair", t, new Vector3(Mathf.Sin(a) * 1.35f, 0.45f, Mathf.Cos(a) * 1.35f), new Vector3(0.5f, 0.1f, 0.5f), boothM, true);
                    Prim.Cube("Back", ch.transform, new Vector3(0, 3.5f, 0), new Vector3(1f, 6f, 0.15f), boothM, false);
                }
                // party hat or cup
                if (!tableModel && i % 2 == 0) Prim.Make(PrimitiveType.Cylinder, "Cup", t, new Vector3(0.3f, 1.12f, 0.1f), new Vector3(0.12f, 0.1f, 0.12f), Mats.Lit(Color.white, 0.8f));
                Tables.Add(t);
            }
        }

        void BuildModelDecor()
        {
            // framed posters of the cast on the north wall, between the stages, and two on the office-side wall
            string[] who = { "zayed", "bubbles", "taffy", "sherbet" }; float[] px = { -12f, -4.5f, 4.5f, 12f };
            for (int i = 0; i < 4; i++) Place("poster_" + who[i], new Vector3(px[i], 1.9f, 16.82f), 180f);
            Place("poster_golden", new Vector3(-3f, 1.9f, -1.38f), 0f); Place("poster_zayed", new Vector3(8f, 1.9f, -1.38f), 0f);
            for (int i = 0; i < 3; i++) Place("arcade", new Vector3(13.2f, 0f, 5f + i * 1.5f), -90f);
            Place("balloons", new Vector3(-3.8f, 0f, 9f), 0f); Place("balloons", new Vector3(4.7f, 0f, 9.2f), 57f);
            for (int k = 0; k < 4; k++) Place("bunting", new Vector3(-4.5f + k * 3f, 3.05f, 12.3f), 180f);
            for (int ix = -2; ix <= 2; ix++) for (int iz = 0; iz < 3; iz++) Place("pendant", new Vector3(ix * 5.5f, 3.4f, 1f + iz * 6f), 0f);
            Place("prize_box", new Vector3(12f, 0f, 12.2f), 197f); Place("shelf", new Vector3(-13.6f, 0f, 9.6f), 90f); Place("exit_door", new Vector3(-9f, 0f, -1.42f), 0f);
            var v = Place("vent", new Vector3(-4.2f, 1.2f, -1.38f), 0f);
            if (v != null)
            {
                var vv = v.AddComponent<VentView>(); vv.Grate = v.transform.Find("VentGrate"); var gl = new GameObject("VentGlow"); gl.transform.SetParent(v.transform, false); gl.transform.localPosition = new Vector3(0, 0, 0.5f);
                vv.Glow = gl.AddComponent<Light>(); vv.Glow.type = LightType.Point; vv.Glow.range = 4f; vv.Glow.color = new Color(1f, 0.55f, 0.1f); vv.Glow.enabled = false; Vent = vv;
            }
            Place("desk", new Vector3(0f, 0f, -7.5f), 0f);
            BuildPolyHavenDecor();
        }

        void BuildPolyHavenDecor()
        {
            // ceiling: fans and caged lights down the dining room, fluorescent strips in the back rooms
            for (int ix = -1; ix <= 1; ix++) PH("ceiling_fan", new Vector3(ix * 8f, 2.88f, 8f), ix * 40f);
            for (int ix = -2; ix <= 2; ix += 2) PH("caged_hanging_light", new Vector3(ix * 5.5f, 2.6f, 14f), 0f);
            PH("mounted_fluorescent_lights", new Vector3(19f, 3.35f, 7f), 90f); PH("mounted_fluorescent_lights", new Vector3(-19f, 3.35f, 7f), 90f); PH("mounted_fluorescent_lights", new Vector3(0f, 3.35f, -6f), 0f);
            // the front counter and little things that make a diner feel lived in
            PH("CashRegister_01", new Vector3(5.5f, 0.9f, 0.2f), 180f); PH("standing_chalkboard_01", new Vector3(-6f, 0f, 1.2f), 25f); PH("WetFloorSign_01", new Vector3(-2.2f, 0f, 3.6f), 40f);
            PH("korean_fire_extinguisher_01", new Vector3(-13.7f, 1.1f, 13f), 90f); PH("potted_plant_01", new Vector3(12.5f, 0f, 1f), 0f); PH("potted_plant_01", new Vector3(-12.5f, 0f, 1f), 40f);
            PH("wall_clock", new Vector3(0f, 2.7f, 16.8f), 180f); PH("fancy_picture_frame_01", new Vector3(-8f, 1.9f, 16.82f), 180f); PH("hanging_picture_frame_01", new Vector3(8f, 1.9f, 16.82f), 180f);
            PH("korean_public_payphone_01", new Vector3(-13.65f, 1.2f, 10f), 90f); PH("security_camera_01", new Vector3(-13.4f, 3.0f, 0.2f), 135f); PH("security_camera_01", new Vector3(13.4f, 3.0f, 0.2f), -135f); PH("security_camera_02", new Vector3(0f, 3.1f, 16.5f), 0f);
            PH("metal_trash_can", new Vector3(-12.5f, 0f, 16f), 20f); PH("metal_trash_can", new Vector3(12.5f, 0f, 16f), 200f); PH("rubber_duck_toy", new Vector3(11.2f, 1.0f, 4.1f), 140f); PH("boombox", new Vector3(-10f, 1.0f, 4f), 20f);
            // office: the second monitor, an alarm clock, a lamp
            PH("television_02", new Vector3(-1.3f, 0.78f, -7.55f), 10f, 1f); PH("alarm_clock_01", new Vector3(1.15f, 0.78f, -7.7f), 200f); PH("desk_lamp_arm_01", new Vector3(-0.85f, 0.78f, -7.9f), 30f);
            PH("drawer_cabinet", new Vector3(-4.3f, 0f, -8.4f), 90f); PH("metal_stool_01", new Vector3(0.2f, 0f, -6.2f), 0f);
            // kitchen and storage
            PH("steel_frame_shelves_02", new Vector3(23.2f, 0f, 5f), -90f); PH("steel_frame_shelves_02", new Vector3(23.2f, 0f, 8f), -90f); PH("plastic_crate_01", new Vector3(21f, 0f, 3.4f), 20f); PH("cardboard_box_01", new Vector3(16f, 0f, 3.5f), 10f);
            PH("wooden_crate_01", new Vector3(15.5f, 0f, 9f), 80f); PH("metal_toolbox", new Vector3(20f, 0f, 10.8f), 130f); PH("industrial_storage_cart", new Vector3(-21f, 0f, 9.8f), 90f); PH("tool_cart", new Vector3(-17f, 0f, 3.2f), 0f);
            PH("wooden_bookshelf_worn", new Vector3(-23.6f, 0f, 6f), 90f); PH("vintage_cabinet_01", new Vector3(-17f, 0f, 11.6f), 180f);
            // the generator room: a real portable generator beside our big one, plus the electrics
            PH("portable_generator", new Vector3(21f, 0f, -2.6f), 200f); PH("power_box_01", new Vector3(17.3f, 1.4f, -5f), 90f); PH("utility_box_01", new Vector3(17.3f, 0f, -3.2f), 90f);
            PH("propane_tank", new Vector3(20.4f, 0f, -4.6f), 0f); PH("modular_industrial_pipes_01", new Vector3(20.8f, 0f, -8.6f), 180f); PH("modular_electric_cables", new Vector3(17.5f, 2.0f, -6.5f), 90f);
        }

        void BuildDecor()
        {
            BuildModelDecor();
            // posters of the cast on the walls (their real faces)
            string[] posters = { "zayed", "bubbles", "taffy", "sherbet", "golden" };
            for (int i = 0; i < 5; i++)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(q.GetComponent<Collider>()); q.name = "Poster";
                q.transform.SetParent(Root, false); q.transform.position = new Vector3(-12.5f + i * 6f, 2f, -1.3f); q.transform.rotation = Quaternion.Euler(0, 180, 0);
                q.transform.localScale = new Vector3(1.4f, 1.4f, 1f); q.GetComponent<Renderer>().sharedMaterial = Mats.Tex(Characters.Face(posters[i]), 0.1f);
            }
            // arcade cabinets east wall
            for (int i = 0; i < 3; i++)
            {
                var a = Prim.Cube("Arcade", Root, new Vector3(13.2f, 0.9f, 12.5f - i * 1.6f), new Vector3(0.9f, 1.8f, 1f), darkM, true);
                Prim.Cube("Screen", a.transform, new Vector3(-0.51f, 0.3f, 0), new Vector3(0.02f, 0.3f, 0.7f), Mats.Emissive(new Color(0.2f, 0.9f, 0.5f), 1.5f));
            }
            // the "prize box" by the west wall: a tall dark crate with a music-box hum
            Prim.Cube("PrizeBox", Root, new Vector3(-12.6f, 1.2f, 10f), new Vector3(1.8f, 2.4f, 1.8f), Mats.Lit(new Color(0.1f, 0.08f, 0.1f), 0.5f), true);
            // ceiling bulbs over the dining room: dim and warm
            for (int ix = -2; ix <= 2; ix++) for (int iz = 0; iz < 2; iz++)
            {
                var l = new GameObject("Bulb"); l.transform.SetParent(Root, false); l.transform.position = new Vector3(ix * 5.5f, Wall - 0.3f, 2f + iz * 8f);
                var lt = l.AddComponent<Light>(); lt.type = LightType.Point; lt.range = 8f; lt.intensity = 0.55f; lt.color = new Color(1f, 0.72f, 0.45f);
                var fl = l.AddComponent<FlickerLight>(); fl.L = lt; fl.Base = 0.55f; Flickers.Add(fl); Bulbs.Add(lt);
                Prim.Sphere("Glass", l.transform, Vector3.zero, Vector3.one * 0.25f, Mats.Emissive(new Color(1f, 0.8f, 0.5f), 1.5f));
            }
        }

        // ---- office ---------------------------------------------------------------------------------
        void BuildOffice()
        {
            var desk = Prim.Cube("Desk", Root, new Vector3(0, 0.55f, -7.6f), new Vector3(3.4f, 0.12f, 1.2f), woodM, true);
            Prim.Cube("DeskBase", Root, new Vector3(0, 0.28f, -7.6f), new Vector3(3.2f, 0.56f, 1f), darkM, true);
            DeskSpot = Prim.Pivot("DeskSpot", Root, new Vector3(0, 0, -6.6f));
            // monitor
            Prim.Cube("MonitorBody", Root, new Vector3(0, 1.2f, -7.9f), new Vector3(1.4f, 0.9f, 0.1f), darkM, false);
            var scr = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(scr.GetComponent<Collider>()); scr.name = "MonitorScreen";
            scr.transform.SetParent(Root, false); scr.transform.position = new Vector3(0, 1.2f, -7.84f); scr.transform.rotation = Quaternion.Euler(0, 180, 0); scr.transform.localScale = new Vector3(1.25f, 0.75f, 1f);
            MonitorRenderer = scr.GetComponent<Renderer>(); MonitorRenderer.sharedMaterial = Mats.Emissive(new Color(0.15f, 0.5f, 0.35f), 1.1f); MonitorScreen = scr.transform;
            var hit = Prim.Cube("MonitorHit", Root, new Vector3(0, 1.0f, -7.6f), new Vector3(1.8f, 1.2f, 1.4f), null, false); hit.GetComponent<Renderer>().enabled = false;
            hit.AddComponent<BoxCollider>(); var ia = hit.AddComponent<Interactable>(); ia.Kind = "monitor"; ia.Prompt = "Use the monitor";
            // phone
            PhoneSpot = Prim.Cube("Phone", Root, new Vector3(1.3f, 0.65f, -7.5f), new Vector3(0.3f, 0.12f, 0.3f), Mats.Lit(new Color(0.1f, 0.1f, 0.4f)), true).transform;
            var pi = PhoneSpot.gameObject.AddComponent<Interactable>(); pi.Kind = "phone"; pi.Prompt = "Answer the phone";
            // door panel + frame
            var doorRoot = new GameObject("OfficeDoor").transform; doorRoot.SetParent(Root, false); doorRoot.localPosition = new Vector3(0, 0, -1.5f);
            var panel = Prim.Cube("Panel", doorRoot, new Vector3(0, Wall / 2f - 0.2f, 0), new Vector3(3.9f, Wall - 0.4f, 0.2f), metalM, true);
            Door = doorRoot.gameObject.AddComponent<DoorView>(); Door.Panel = panel.transform; Door.Height = Wall; Door.Closed = false;
            var dsw = Prim.Cube("DoorButton", Root, new Vector3(2.4f, 1.2f, -2.2f), new Vector3(0.25f, 0.35f, 0.1f), redM, true);
            var di = dsw.AddComponent<Interactable>(); di.Kind = "door"; di.Prompt = "Door";
            // lamp
            var l = new GameObject("OfficeLamp"); l.transform.SetParent(Root, false); l.transform.position = new Vector3(0, 2.7f, -6.5f);
            OfficeLamp = l.AddComponent<Light>(); OfficeLamp.type = LightType.Point; OfficeLamp.range = 9f; OfficeLamp.intensity = 0.7f; OfficeLamp.color = new Color(1f, 0.85f, 0.6f);
            var fl = l.AddComponent<FlickerLight>(); fl.L = OfficeLamp; fl.Base = 0.7f; fl.Flicker = 0.08f; Flickers.Add(fl);
            // hide-under-desk spot
            var hd = Prim.Cube("DeskHide", Root, new Vector3(0, 0.3f, -7.1f), new Vector3(2.6f, 0.6f, 1.0f), null, false); hd.GetComponent<Renderer>().enabled = false; hd.AddComponent<BoxCollider>().isTrigger = true; hd.name = "TableHide";
        }

        void BuildKitchen()
        {
            Prim.Cube("Counter", Root, new Vector3(-22.5f, 0.5f, 4f), new Vector3(1.2f, 1f, 5f), metalM, true);
            Prim.Cube("Oven", Root, new Vector3(-20f, 0.8f, 11.4f), new Vector3(3f, 1.6f, 1.2f), darkM, true);
            var l = new GameObject("KitchenLight"); l.transform.SetParent(Root, false); l.transform.position = new Vector3(-19f, 2.9f, 7f);
            var lt = l.AddComponent<Light>(); lt.type = LightType.Point; lt.range = 9f; lt.intensity = 0.45f; lt.color = new Color(0.8f, 0.9f, 1f);
            var fl = l.AddComponent<FlickerLight>(); fl.L = lt; fl.Base = 0.45f; fl.Flicker = 0.35f; Flickers.Add(fl); Bulbs.Add(lt);
        }

        void BuildStorage()
        {
            for (int i = 0; i < 5; i++) Prim.Cube("Shelf" + i, Root, new Vector3(23.2f, 1.1f, 3.5f + i * 1.7f), new Vector3(0.9f, 2.2f, 1.4f), woodM, true);
            Prim.Cube("Boxes", Root, new Vector3(16f, 0.6f, 10.5f), new Vector3(2f, 1.2f, 1.6f), Mats.Lit(new Color(0.4f, 0.3f, 0.2f)), true);
            var l = new GameObject("StorageLight"); l.transform.SetParent(Root, false); l.transform.position = new Vector3(19f, 2.9f, 7f);
            var lt = l.AddComponent<Light>(); lt.type = LightType.Point; lt.range = 8f; lt.intensity = 0.4f; lt.color = new Color(0.9f, 0.7f, 0.5f);
            var fl = l.AddComponent<FlickerLight>(); fl.L = lt; fl.Base = 0.4f; Flickers.Add(fl); Bulbs.Add(lt);
        }

        void BuildHall()
        {
            // generator room at the end of the hall
            var gen = Prim.Cube("Generator", Root, new Vector3(19f, 1f, -7.8f), new Vector3(2.8f, 2f, 1.2f), Mats.Lit(new Color(0.15f, 0.25f, 0.15f), 0.4f, 0.4f), true);
            GeneratorPanel = Prim.Cube("GenPanel", gen.transform, new Vector3(0, 0.1f, 0.52f), new Vector3(0.5f, 0.4f, 0.04f), Mats.Emissive(new Color(0.2f, 1f, 0.3f), 2f), false).transform;
            var it = gen.AddComponent<Interactable>(); it.Kind = "generator"; it.Prompt = "Hold to boot the power"; it.Hold = true;
            var l = new GameObject("GenLight"); l.transform.SetParent(Root, false); l.transform.position = new Vector3(19f, 2.6f, -6f);
            GeneratorLight = l.AddComponent<Light>(); GeneratorLight.type = LightType.Point; GeneratorLight.range = 7f; GeneratorLight.intensity = 0.5f; GeneratorLight.color = new Color(0.4f, 1f, 0.5f);
            var fl = l.AddComponent<FlickerLight>(); fl.L = GeneratorLight; fl.Base = 0.5f; fl.Flicker = 0.4f; Flickers.Add(fl); Bulbs.Add(GeneratorLight);
            // the breaker closet beside Stage C: lever on the east wall near the main stage
            var br = Prim.Cube("BreakerBox", Root, new Vector3(13.6f, 1.4f, 15.5f), new Vector3(0.5f, 1.4f, 1.2f), metalM, true);
            BreakerPanel = Prim.Cube("Lever", br.transform, new Vector3(-0.6f, 0.1f, 0), new Vector3(0.1f, 0.6f, 0.12f), redM, false).transform;
            var bi = br.AddComponent<Interactable>(); bi.Kind = "breaker"; bi.Prompt = "Throw the breaker";
            var bl = new GameObject("BreakerLight"); bl.transform.SetParent(Root, false); bl.transform.position = new Vector3(12.6f, 2.4f, 15.5f);
            BreakerLight = bl.AddComponent<Light>(); BreakerLight.type = LightType.Point; BreakerLight.range = 5f; BreakerLight.intensity = 0.4f; BreakerLight.color = new Color(1f, 0.2f, 0.1f);
            // exit door (front entrance) in the south wall of the dining room, west of the office
            ExitDoor = Prim.Cube("ExitDoor", Root, new Vector3(-9f, 1.4f, -1.4f), new Vector3(1.8f, 2.8f, 0.2f), woodM, true).transform;
            var ex = ExitDoor.gameObject.AddComponent<Interactable>(); ex.Kind = "exit"; ex.Prompt = "Leave through the front door";
        }

        // ---- lockers, pickups, barricades -------------------------------------------------------------
        void BuildLockers()
        {
            for (int i = 0; i < 3; i++)
            {
                V2 hp = map.HidePos[i];
                var lk = Prim.Cube("Locker" + i, Root, new Vector3(hp.X, 1.1f, hp.Z), new Vector3(1.0f, 2.2f, 0.9f), Mats.Lit(new Color(0.18f, 0.24f, 0.3f), 0.4f, 0.5f), true);
                if (i == 0) lk.transform.rotation = Quaternion.Euler(0, 90, 0); else if (i == 1) lk.transform.rotation = Quaternion.Euler(0, -90, 0); else lk.transform.rotation = Quaternion.Euler(0, 90, 0);
                var ia = lk.AddComponent<Interactable>(); ia.Kind = "locker"; ia.Index = i; ia.Prompt = "Hide";
                Prim.Cube("Slits", lk.transform, new Vector3(0, 0.3f, 0.51f), new Vector3(0.6f, 0.2f, 0.02f), darkM);
                Lockers.Add(lk.transform);
            }
        }

        void BuildPickups()
        {
            V2[] spots = { new V2(-17, 3), new V2(17, 10), new V2(-3, 15.5f), new V2(7, 1), new V2(-12, 13), new V2(12, 8), new V2(19, -3), new V2(-6, 6) };
            for (int i = 0; i < spots.Length; i++)
            {
                bool battery = i % 3 != 2;
                var p = Prim.Make(battery ? PrimitiveType.Cylinder : PrimitiveType.Cylinder, battery ? "Battery" : "Glass", Root, new Vector3(spots[i].X, 0.55f, spots[i].Z),
                    battery ? new Vector3(0.12f, 0.15f, 0.12f) : new Vector3(0.14f, 0.12f, 0.14f), battery ? Mats.Emissive(new Color(0.3f, 1f, 0.4f), 1.2f) : Mats.Lit(new Color(0.7f, 0.85f, 1f, 1f), 0.9f), true);
                var col = p.GetComponent<Collider>(); col.isTrigger = true;
                var ia = p.AddComponent<Interactable>(); ia.Kind = battery ? "battery" : "glass"; ia.Prompt = battery ? "Take battery" : "Take glass"; Pickups.Add(ia);
            }
        }

        void BuildBarricades()
        {
            // Night 5 hour 3+: planks across some doorways force a longer route
            Vector3[] pos = { new Vector3(-14, 1.3f, 7), new Vector3(14, 1.3f, 7) };
            foreach (var p in pos)
            {
                var b = Prim.Cube("Barricade", Root, p, new Vector3(0.4f, 2.6f, 3f), Mats.Lit(new Color(0.25f, 0.16f, 0.1f), 0.1f), true);
                b.SetActive(false); Barricades.Add(b);
            }
        }

        void BuildCamSpots()
        {
            string[] names = { "STAGE A", "STAGE B", "STAGE C", "DINING", "KITCHEN", "STORAGE", "ENTRY" };
            Vector3[] pos = { new Vector3(-9, 2.8f, 11f), new Vector3(0, 2.8f, 11f), new Vector3(9, 2.8f, 11f), new Vector3(0, 3f, 2f), new Vector3(-17, 3f, 3f), new Vector3(17, 3f, 3.5f), new Vector3(0, 3f, 0.5f) };
            Vector3[] look = { new Vector3(-9, 1.2f, 15), new Vector3(0, 1.2f, 15), new Vector3(9, 1.2f, 15), new Vector3(0, 1, 12), new Vector3(-20, 1, 8), new Vector3(20, 1, 8), new Vector3(0, 1, 8) };
            for (int i = 0; i < names.Length; i++)
            {
                var t = Prim.Pivot("Cam " + names[i], Root, pos[i]); t.LookAt(look[i]); CamSpots[names[i]] = t;
                Prim.Cube("CamBody", t, Vector3.zero, new Vector3(0.25f, 0.2f, 0.4f), darkM);
            }
        }

        void BuildEmergency()
        {
            // dim red emergency lamps: all that is lit while the power is down
            Vector3[] at = { new Vector3(-13.3f, 2.9f, 3f), new Vector3(13.3f, 2.9f, 3f), new Vector3(-13.3f, 2.9f, 12f), new Vector3(13.3f, 2.9f, 12f), new Vector3(0f, 2.9f, 16.5f), new Vector3(0f, 2.9f, 0.6f),
                             new Vector3(-19f, 2.9f, 7f), new Vector3(19f, 2.9f, 7f), new Vector3(19f, 2.9f, -3f), new Vector3(19f, 2.9f, -7f), new Vector3(0f, 2.9f, -4f) };
            foreach (var p in at)
            {
                var g = new GameObject("EmergencyLamp"); g.transform.SetParent(Root, false); g.transform.localPosition = p;
                var l = g.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.1f, 0.06f); l.range = 8f; l.intensity = 0.9f; Emergency.Add(l);
                Prim.Cyl("Housing", g.transform, Vector3.zero, new Vector3(0.22f, 0.04f, 0.22f), darkM); Prim.Sphere("Lens", g.transform, new Vector3(0, -0.05f, 0), new Vector3(0.2f, 0.1f, 0.2f), Mats.Emissive(new Color(1f, 0.1f, 0.06f), 3f));
            }
        }

        public void SetLighting(Lighting l)
        {
            powerUpT = -1f;
            foreach (var f in Flickers) { f.Dead = l == Lighting.Out; f.Dim = l == Lighting.Lit ? 1f : 0f; }
            foreach (var e in Emergency) e.enabled = l == Lighting.Emergency;
        }

        /// <summary>The lights stutter on, one flicker at a time, once the generator is up.</summary>
        public void StartPowerUp() { powerUpT = 0f; foreach (var f in Flickers) f.Dead = false; }

        void Update()
        {
            if (powerUpT < 0f) return;
            powerUpT += Time.deltaTime; float t = powerUpT; float dim;
            if (t < 0.5f) dim = 0f; else if (t < 0.65f) dim = 0.9f; else if (t < 0.95f) dim = 0f; else if (t < 1.1f) dim = 0.55f; else if (t < 1.35f) dim = 0.05f; else if (t < 2.1f) dim = 0.7f + 0.3f * Mathf.PerlinNoise(t * 30f, 1f) * (Mathf.PerlinNoise(t * 9f, 4f) > 0.35f ? 1f : 0f); else dim = 1f;
            foreach (var f in Flickers) f.Dim = dim;
            if (t > 1.3f) foreach (var e in Emergency) e.enabled = false;
            if (t > 2.3f) { powerUpT = -1f; foreach (var f in Flickers) f.Dim = 1f; }
        }

        // ---- runtime state --------------------------------------------------------------------------------
        public void SetDark(bool dark, float level = 0.12f) { foreach (var f in Flickers) f.Dim = dark ? level : 1f; }
        public void SetPowerOut(bool out_) { foreach (var f in Flickers) f.Dead = out_; if (OfficeLamp != null && out_) { } }
    }
}
