using System.Collections.Generic;
using UnityEngine;
using Fnaz.Core;

namespace Fnaz.Game
{
    /// <summary>Top-level game: menus, nights, interactions, jumpscares, monitor, ending. One MonoBehaviour owns the loop.</summary>
    public sealed class GameFlow : MonoBehaviour
    {
        enum S { Menu, Controls, Custom, Card, Playing, Monitor, Hiding, Dead, Won, Pause, Ending, Ach, Cutscene }
        S state = S.Menu, resume = S.Playing;

#if FNAZ_DEMO
        public const bool Demo = true;     // demo build: Nights 1 and 2 only
#else
        public const bool Demo = false;
#endif
        AchUi ach; readonly int[] lockerUses = new int[3]; bool prevExhausted; float tableT; bool campAwarded;
        // cutscene state: a scripted step function runs for a duration, the player cannot move, Space skips
        float csT, csDur, csFov; System.Action<float> csStep; System.Action csEnd; string csName = ""; Quaternion csRot0; Vector3 csPos0;
        PostFx pfxPlayer, pfxMenu;
        Hud hud; AudioBank audio; Diner diner; Player player; Director dir; readonly World world = new World();
        readonly AnimatronicView[] views = new AnimatronicView[4];
        Camera menuCam, monCam; RenderTexture rt;
        int night = 1; int[] custom = { 5, 5, 5, 0 }; bool customNight;
        float cardT, wonT, deadT, endT, callT, distractT, bootYaw, holdT, stepT, hourToastT;
        bool callPlayed, callRinging, canLeave, falconArmedYaw, endingStarted;
        Who killer; int camIndex; string objective = "";
        readonly string[] camNames = { "STAGE A", "STAGE B", "STAGE C", "DINING", "KITCHEN", "STORAGE", "ENTRY" };
        float[] stepTimers = new float[4];
        float[] barkCooldown = new float[4];
        Interactable lastHold;

        // ===== bootstrap =================================================================================
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindObjectOfType<GameFlow>() != null) return;
            var g = new GameObject("FNAZ"); DontDestroyOnLoad(g); g.AddComponent<GameFlow>();
        }

        void Awake()
        {
            Application.targetFrameRate = 60; QualitySettings.vSyncCount = 1; AudioListener.volume = 1f;
            foreach (var c in FindObjectsOfType<Camera>()) c.gameObject.SetActive(false);   // drop any default scene camera
            foreach (var l in FindObjectsOfType<Light>()) l.gameObject.SetActive(false);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.045f, 0.045f, 0.06f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = 0.028f; RenderSettings.fogColor = new Color(0.015f, 0.015f, 0.02f);
            hud = new Hud(); ach = new AchUi(); audio = AudioBank.Create(); audio.transform.SetParent(transform);
            diner = Diner.Build(); player = Player.Create(new Vector3(0, 0, -6.5f));
            player.OnFootstep = p => audio.Play2D("step", 0.35f, Random.Range(0.85f, 1.1f));
            var mc = new GameObject("MenuCam"); menuCam = mc.AddComponent<Camera>(); menuCam.clearFlags = CameraClearFlags.SolidColor; menuCam.backgroundColor = Color.black; menuCam.fieldOfView = 60;
            rt = new RenderTexture(640, 360, 16); var mon = new GameObject("MonitorCam"); monCam = mon.AddComponent<Camera>(); monCam.targetTexture = rt; monCam.enabled = false; monCam.fieldOfView = 80; monCam.clearFlags = CameraClearFlags.SolidColor; monCam.backgroundColor = Color.black;
            pfxPlayer = PostFx.Attach(player.Cam); pfxMenu = PostFx.Attach(menuCam); var pm = PostFx.Attach(monCam); pm.Scanlines = 0.16f; pm.Aberration = 0.006f; pm.Grain = 0.14f; pm.Saturation = 0.35f; pm.ShadowTint = new Color(0.05f, 0.35f, 0.15f);
            player.Cam.enabled = false; player.gameObject.SetActive(false);
            ShowMenu();
        }

        // ===== menu / flow ================================================================================
        void ShowMenu()
        {
            hud.MenuT = 0f; BuildMenuScene();
            state = S.Menu; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; audio.SilenceAll();
            DestroyViews(); player.gameObject.SetActive(false); menuCam.gameObject.SetActive(true); menuCam.enabled = true; diner.SetDark(false); diner.SetPowerOut(false);
            for (int i = 0; i < 3; i++) { diner.Curtains[i].Target = 1f; }
            hud.Fade = 0f; hud.ClearSubs();
        }

        void DestroyViews() { for (int i = 0; i < views.Length; i++) if (views[i] != null) { Destroy(views[i].gameObject); views[i] = null; } }

        void StartNight(int n, bool custom_)
        {
            night = n; customNight = custom_;
            NightConfig cfg = custom_ ? new NightConfig { Night = 5, Custom = true, Levels = (int[])custom.Clone() } : NightConfig.ForNight(n);
            dir = new Director(cfg, (uint)(System.Environment.TickCount | 1));
            // custom night with a Falcon: the mission opens the same way, using the Night 5 rules
            ClearMenuScene(); DestroyViews(); var root = diner.transform;
            var built = new[] { Characters.Camel(root), Characters.Cat(root), Characters.Goat(root), Characters.Falcon(root) };
            string[][] barks = { Content.Voices("f2_wZayed").Length > 0 ? Concat(Content.CamelBarks, Content.Voices("f2_wZayed")) : Content.CamelBarks, Concat(Content.CatBarks, Content.Voices("f2_wBubbles")), Concat(Content.GoatBarks, Content.Voices("f2_wTaffy")), Concat(Content.FalconBarks, Content.Voices("f2_wSherbet")) };
            for (int i = 0; i < 4; i++) { views[i] = AnimatronicView.Create(dir.Brains[i], built[i], diner); views[i].LookAt = player.Cam.transform; views[i].Barks = barks[i]; }
            // reset the world
            for (int i = 0; i < 3; i++) { diner.Curtains[i].Target = 1f; diner.Curtains[i].Strain = 0f; }
            if (diner.Vent != null) diner.Vent.Close();
            diner.Door.Closed = false; diner.SetPowerOut(false); diner.SetLighting(Lighting.Emergency); foreach (var b in diner.Barricades) b.SetActive(false);
            foreach (var p in diner.Pickups) { p.Taken = false; p.gameObject.SetActive(true); }
            diner.GeneratorLight.color = new Color(0.4f, 1f, 0.5f); diner.BreakerLight.enabled = false;
            player.gameObject.SetActive(true); player.Cc.enabled = false; player.transform.position = new Vector3(0, 0, -6.2f); player.Cc.enabled = true;
            player.Yaw = 0; player.Pitch = 0; player.Stamina = 100f; player.Batteries = 1; player.Glasses = 1; player.Hidden = false; player.Frozen = false; player.ExhaustedLock = false;
            player.Look(0, 0); player.Cam.enabled = true; menuCam.gameObject.SetActive(false);
            world.Hiding = -1; world.Distraction = -1; canLeave = false; callPlayed = false; callRinging = false; callT = 6f; endingStarted = false; falconArmedYaw = false;
            for (int i = 0; i < 3; i++) lockerUses[i] = 0; prevExhausted = false; tableT = 0f; campAwarded = false;
            objective = "The power is down. Boot the generator in the east hall."; hud.ClearSubs(); hud.Fade = 1f; state = S.Card; cardT = 0f; Cursor.lockState = CursorLockMode.None; audio.SilenceAll();
        }

        static string[] Concat(string[] a, string[] b) { var l = new List<string>(a); l.AddRange(b); return l.ToArray(); }

        // ===== update ======================================================================================
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f); hud.Tick(dt); ach.Tick(dt);
            switch (state)
            {
                case S.Menu: MenuCamTick(dt); break;
                case S.Card:
                    cardT += dt; if (cardT > 3.2f) { hud.Fade = 0f; Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; audio.Play2D("chime", 0.5f); StartNightIntro(); }
                    break;
                case S.Cutscene: CutsceneTick(dt); break;
                case S.Playing: case S.Hiding: PlayTick(dt); break;
                case S.Monitor: MonitorTick(dt); break;
                case S.Dead: DeadTick(dt); break;
                case S.Won: WonTick(dt); break;
                case S.Ending: EndingTick(dt); break;
                case S.Pause: break;
            }
            diner.SetPowerOut(dir != null && dir.PowerOut && state != S.Menu);
            if (pfxPlayer != null) { pfxPlayer.Fear = Mathf.Lerp(pfxPlayer.Fear, fearNow, 1f - Mathf.Exp(-4f * dt)); pfxPlayer.Grain = 0.07f + (dir != null ? Mathf.Clamp01(1f - dir.Sanity) * 0.08f : 0f); }
        }

        // ===== title-screen scene: the cast on their stages, dust in the air, the Falcon blinking in at the back =====
        readonly List<Characters.Built> menuCast = new List<Characters.Built>(); Characters.Built menuFalcon; GameObject dust; Light menuLight;
        void BuildMenuScene()
        {
            ClearMenuScene();
            var root = diner.transform; var map = Perceiver.Map;
            Characters.Built[] bs = { Characters.Camel(root), Characters.Cat(root), Characters.Goat(root) };
            for (int i = 0; i < 3; i++) { var b = bs[i]; b.Root.transform.position = new Vector3(map.Pos[i].X, 0.5f, map.Pos[i].Z); b.Anim.Play(Mood.Perform); b.Anim.LookTarget = menuCam.transform; menuCast.Add(b); }
            menuFalcon = Characters.Falcon(root); menuFalcon.Root.transform.position = new Vector3(5.5f, 0f, 5.5f); menuFalcon.Anim.Play(Mood.Idle); menuFalcon.Anim.LookTarget = menuCam.transform; menuCast.Add(menuFalcon);
            dust = new GameObject("Dust"); dust.transform.position = new Vector3(0, 2f, 7f);
            var ps = dust.AddComponent<ParticleSystem>(); var m = ps.main; m.loop = true; m.startLifetime = 12f; m.startSpeed = 0.04f; m.startSize = 0.035f; m.maxParticles = 500; m.startColor = new Color(1f, 0.85f, 0.6f, 0.35f);
            var em = ps.emission; em.rateOverTime = 45f; var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(22f, 4f, 18f);
            dust.GetComponent<ParticleSystemRenderer>().material = Mats.Transparent(Color.white);
            var ml = new GameObject("MenuLight"); menuLight = ml.AddComponent<Light>(); menuLight.type = LightType.Point; menuLight.range = 16f; menuLight.intensity = 0.8f; menuLight.color = new Color(1f, 0.7f, 0.45f);
        }
        void ClearMenuScene()
        {
            foreach (var b in menuCast) if (b != null && b.Root != null) Destroy(b.Root); menuCast.Clear(); menuFalcon = null;
            if (dust != null) Destroy(dust); if (menuLight != null) Destroy(menuLight.gameObject);
        }

        float orbit;
        void MenuCamTick(float dt)
        {
            // slow dolly down the aisle toward the stages, swaying like a handheld camera; curtains breathe; the Falcon blinks in
            orbit += dt; float u = (orbit * 0.035f) % 1f; float z = Mathf.Lerp(-0.2f, 7.5f, Ease.InOutSine(u < 0.5f ? u * 2f : 2f - u * 2f));
            menuCam.transform.position = new Vector3(Mathf.Sin(orbit * 0.21f) * 2.2f, 1.55f + Mathf.Sin(orbit * 0.9f) * 0.03f, z);
            menuCam.transform.rotation = Quaternion.Euler(-2f + Mathf.Sin(orbit * 0.4f) * 1.5f, Mathf.Sin(orbit * 0.17f) * 8f, Mathf.Sin(orbit * 0.31f) * 0.8f);
            for (int i = 0; i < 3; i++) diner.Curtains[i].Target = Mathf.Clamp01(0.55f + 0.45f * Mathf.Sin(orbit * 0.18f + i * 1.7f));
            if (menuLight != null) { menuLight.transform.position = menuCam.transform.position + new Vector3(0.4f, 0.6f, 1.5f); menuLight.intensity = 0.8f * (0.8f + 0.2f * Mathf.PerlinNoise(orbit * 8f, 2f)); }
            if (menuFalcon != null) { bool show = (orbit % 13f) > 8.4f && (orbit % 13f) < 8.95f; foreach (var r in menuFalcon.Root.GetComponentsInChildren<Renderer>(true)) r.enabled = show; if (menuFalcon.EyeLight != null) menuFalcon.EyeLight.enabled = show; }
            audio.SetFear(0.18f + 0.1f * Mathf.Sin(orbit * 0.5f), 1f);
        }
        // ===== cutscenes ===================================================================================
        void StartCutscene(string name, float duration, System.Action<float> step, System.Action onEnd)
        {
            csName = name; csDur = duration; csT = 0f; csStep = step; csEnd = onEnd; csRot0 = player.Cam.transform.rotation; csPos0 = player.Cam.transform.position; csFov = player.Cam.fieldOfView;
            player.Frozen = true; state = S.Cutscene; Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        }

        void CutsceneTick(float dt)
        {
            csT += dt; hud.Letterbox = Mathf.Lerp(hud.Letterbox, (csT < csDur - 0.5f) ? 1f : 0f, 1f - Mathf.Exp(-9f * dt));
            if (csStep != null) csStep(csT);
            audio.SetFear(Mathf.Max(fearNow, 0.4f), dir != null && dir.Dark ? 0.4f : 1f);
            if ((Input.GetKeyDown(KeyCode.Space) && csT > 0.8f) || csT >= csDur) EndCutscene();
        }

        void EndCutscene()
        {
            // hand the camera back to the player exactly where the scene left it, so nothing snaps
            Vector3 f = player.Cam.transform.forward; player.Yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
            float pit = player.Cam.transform.eulerAngles.x; if (pit > 180f) pit -= 360f; player.Pitch = Mathf.Clamp(pit, -80f, 80f);
            player.transform.rotation = Quaternion.Euler(0, player.Yaw, 0); player.Cam.transform.localRotation = Quaternion.Euler(player.Pitch, 0, 0);
            player.Cam.fieldOfView = 72f; player.Frozen = false; hud.Letterbox = 0f; hud.ClearSubs(); state = S.Playing;
            var end = csEnd; csEnd = null; csStep = null; if (end != null) end();
        }

        /// <summary>The story scene before every night (see Cutscenes.cs). Custom nights get a plain establishing push instead.</summary>
        void StartNightIntro()
        {
            var shots = Cutscenes.ForNight(customNight ? 1 : night); var fired = new System.Collections.Generic.HashSet<int>();
            hud.ShowToast((customNight ? "Custom Night" : Content.NightTitles[Mathf.Clamp(night - 1, 0, 4)]) + "   -   12 AM", 2.6f);   // title card, kept off the caption queue so the story captions stay in step with the shots
            StartCutscene("nightIntro", Cutscenes.Total(shots) + 0.4f, t => hud.Fade = Cutscenes.Evaluate(shots, Mathf.Min(t, Cutscenes.Total(shots)), player.Cam, fired,
                (c, d) => hud.Subtitle(c, d), sfx => audio.Play2D(sfx, 0.5f), v => audio.Voice(v, 0.9f)), () => hud.Fade = 0f);
        }

        /// <summary>
        /// Night 5, the Falcon's entrance. The generator has just booted and the lights are out. The game stops, the camera is
        /// dragged around toward the thing behind you, his eyes ignite, he grins, and the chase begins.
        /// </summary>
        void StartFalconEntrance()
        {
            var fv = views[(int)Who.Falcon]; fv.ForceMood = Mood.Idle; dir.SetFlash(false); player.SetFlash(false, 0f);
            bool voiced = false, stung = false, tilted = false, lunged = false, rose = false;
            hud.Static = 0.5f; audio.Play2D("static", 0.5f);
            // Beats (seconds):  0-0.9 dead silence, the lights are out   |  0.9-3.0 your head is pulled around, slowly   |  3.0-4.4 vertigo push-in, he tilts his head
            // 4.4 he raises his arms and his eyes ignite   |  5.2 the voice and the grin   |  6.0 lunge  |  7.2 the chase begins
            StartCutscene("falconEntrance", 7.4f, t =>
            {
                var cam = player.Cam.transform; Vector3 head = fv.transform.position + Vector3.up * 2.45f;
                Quaternion toF = Quaternion.LookRotation(head - cam.position);
                // camera: a slow, reluctant turn with a small overshoot, then a vertigo effect (lens narrows as the camera drifts back)
                float turn = Ease.OutBack(Mathf.Clamp01((t - 0.9f) / 2.1f));
                cam.rotation = Quaternion.SlerpUnclamped(csRot0, toF, Mathf.Min(turn, 1.04f));
                float vert = Ease.InOutSine(Mathf.Clamp01((t - 3.0f) / 2.6f));
                player.Cam.fieldOfView = Mathf.Lerp(csFov, 40f, vert) - (t > 6.0f ? Mathf.Clamp01((t - 6.0f) / 0.5f) * 8f : 0f);
                Vector3 back = -cam.forward * (vert * 0.55f);
                float shake = t < 3.0f ? 0.0025f : 0.004f + (t - 3.0f) * 0.004f + (t > 6.0f ? 0.04f : 0f);
                cam.position = csPos0 + back + new Vector3(Mathf.Sin(t * 31f), Mathf.Cos(t * 27f), Mathf.Sin(t * 19f)) * shake;
                fv.LookAt = cam; fv.Body.Anim.LookTarget = t > 3.0f ? cam : null;
                // the Falcon: still, then a head tilt, then arms rising, then the lunge
                if (t > 3.1f && !tilted) { tilted = true; fv.ForceMood = Mood.Search; audio.Play2D("click", 0.5f, 0.5f); }
                if (t > 4.4f && !rose) { rose = true; fv.ForceMood = Mood.Stalk; hud.Flash = 0.25f; hud.FlashColor = new Color(1f, 0.55f, 0.1f); audio.Play2D("slam", 0.5f, 0.4f); }
                if (fv.Body.EyeLight != null) fv.Body.EyeLight.intensity = t < 4.4f ? Mathf.Clamp01((t - 2.6f) / 1.8f) * (0.6f + 0.4f * Mathf.PerlinNoise(t * 25f, 1f)) * 2.2f : 3.4f + Mathf.Sin(t * 60f) * 0.6f;
                if (t > 5.2f && !voiced) { voiced = true; fv.Bark("falcon_guard"); hud.Subtitle("It be the night guard!", 2.2f); }
                if (t > 6.0f && !lunged) { lunged = true; fv.ForceMood = Mood.Lunge; audio.Play2D("scream", 0.35f, 0.5f); }
                if (t > 6.5f && !stung) { stung = true; audio.Play2D("slam", 0.9f, 0.6f); hud.Flash = 0.5f; hud.FlashColor = Color.white; hud.Static = 0.7f; fv.ForceMood = Mood.Hunt; }
                fearNow = Mathf.Clamp01(0.3f + t / 5f);
            }, () => { fv.ForceMood = null; objective = "Run. Do not look into his eyes."; hud.ShowToast("RUN"); });
        }

        void PlayTick(float dt)
        {
            if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.Escape)) { resume = state; state = S.Pause; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; return; }
            // look and move
            player.Look(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
            bool hiding = state == S.Hiding;
            if (hiding) { float dy = Mathf.DeltaAngle(player.Yaw, lockerYaw); if (Mathf.Abs(dy) > 35f) player.Yaw = lockerYaw + Mathf.Sign(-dy) * 35f; player.Pitch = Mathf.Clamp(player.Pitch, -20f, 20f); }
            var mv = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            float shake = Mathf.Clamp01(1f - dir.Sanity) * 1.5f + (state == S.Hiding ? 0.2f : 0f);
            player.Step(dt, hiding ? Vector2.zero : mv, Input.GetKey(KeyCode.LeftShift), Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C), shake);

            // flashlight, battery, glass
            if (Input.GetKeyDown(KeyCode.F)) { dir.SetFlash(!dir.FlashOn); audio.Play2D("click", 0.6f); }
            if (Input.GetKeyDown(KeyCode.R) && player.Batteries > 0 && dir.Battery < 99f) { player.Batteries--; dir.Battery = 100f; player.PlaySwap(); audio.Play2D("click", 0.8f); hud.ShowToast("Battery replaced"); }
            if (Input.GetKeyDown(KeyCode.G) && player.Glasses > 0 && !hiding) ThrowGlass();
            player.SetFlash(dir.FlashOn, dir.Battery / 100f); player.Viewmodel(dt, Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"), dir.FlashOn, dir.Battery / 100f);

            // interaction
            Interactable ia = hiding ? null : player.Probe();
            bool holding = false; float holdFrac = -1f; string prompt = null;
            if (hiding) { prompt = "Leave the locker"; if (Input.GetKeyDown(KeyCode.E)) ExitLocker(); }
            else if (ia != null) { prompt = PromptFor(ia); if (Interact(ia, dt, out holding, out holdFrac)) { } }
            if (!holding) { dir.CancelBoot(); dir.ReleaseReset(); holdT = 0f; }
            promptText = prompt; promptHold = holdFrac;

            // phone
            if (callT > 0f) { callT -= dt; if (callT <= 0f && !callPlayed) { callRinging = true; } }
            if (callRinging && !audio.VoiceBusy && Time.frameCount % 90 == 0) audio.Play2D("ring", 0.6f);

            // perception -> AI -> consequences
            world.EyeContact = false; world.Distraction = distractT > 0f ? world.Distraction : -1; if (distractT > 0f) distractT -= dt;
            Perceiver.Fill(world, player, diner, views, bootYaw, dir.Dark && dir.Phase == Mission.Dark);
            if (!(dir.Dark)) world.LookedBehind = false;
            world.HidingUnseen = hidingUnseen;
            dir.Tick(dt, world);
            foreach (var e in dir.Events) Handle(e);
            if (state != S.Playing && state != S.Hiding) return;
            TrackAchievements(dt);
            Sync(dt);
        }

        string promptText; float promptHold;

        void TrackAchievements(float dt)
        {
            if (player.ExhaustedLock && !prevExhausted) Achievements.Add("breath"); prevExhausted = player.ExhaustedLock;
            // hiding under a table while something walks past
            bool near = false; for (int i = 0; i < 4; i++) if (dir.Brains[i].Active && Vector3.Distance(views[i].transform.position, player.transform.position) < 4f) near = true;
            if (world.UnderTable && near) { tableT += dt; if (tableT > 2f) Achievements.Unlock("table"); } else tableT = Mathf.Max(0f, tableT - dt);
            if (!campAwarded && dir.Stationary > 30.5f && dir.Brains[(int)Who.Cat].Level > 0) { campAwarded = true; Achievements.Unlock("camper"); }
        }

        string PromptFor(Interactable ia)
        {
            switch (ia.Kind)
            {
                case "curtain": { var c = dir.Curtains[ia.Index]; return c.Closed ? (c.Pressure > 0.25f ? "Pull it tight" : "Pull it tight (holding)") : "Close the curtain"; }
                case "door": return dir.DoorClosed ? "Open the door" : "Shut the door";
                case "monitor": return dir.PowerFault == Fault.NeedReset || dir.PowerFault == Fault.Resetting ? "Hold to engage the power reset" : (dir.PowerFault == Fault.NeedBreaker ? "Reset running... " + Mathf.CeilToInt(dir.ResetTimer) + "s" : "Use the monitor");
                case "breaker": return dir.PowerFault == Fault.NeedBreaker ? (dir.ResetTimer > 0f ? "Wait for the reset (" + Mathf.CeilToInt(dir.ResetTimer) + "s)" : "Throw the breaker") : "Breaker";
                case "exit": return canLeave ? "Leave through the front door" : "Locked until 6 AM";
                default: return ia.Prompt;
            }
        }

        bool Interact(Interactable ia, float dt, out bool holding, out float frac)
        {
            holding = false; frac = -1f; bool press = Input.GetKeyDown(KeyCode.E), held = Input.GetKey(KeyCode.E);
            switch (ia.Kind)
            {
                case "curtain":
                    if (press) { var c = dir.Curtains[ia.Index]; var b = dir.Brains[ia.Index];
                        if (c.Closed) { dir.Tighten(ia.Index); Achievements.Add("curtains"); audio.Play2D("swish", 0.7f); hud.ShowToast(Content.CurtainNames[ia.Index] + " pulled tight"); }
                        else { dir.SetCurtain(ia.Index, true); audio.Play2D("swish", 0.8f); }
                        if (b.State != BState.OnStage && b.Level > 0) hud.ShowToast("Nobody behind it any more..."); }
                    break;
                case "door":
                    if (press) { if (dir.PowerOut) hud.ShowToast("No power"); else if (dir.FaultActive) hud.ShowToast("The door is dead"); else { dir.SetDoor(!dir.DoorClosed); audio.Play2D("slam", 0.8f); } }
                    break;
                case "monitor":
                    if (dir.PowerFault == Fault.NeedReset || dir.PowerFault == Fault.Resetting)
                    { if (held) { holding = true; if (dir.EngageReset(dt)) { audio.Play2D("power", 0.7f); hud.ShowToast("Reset engaged. Now throw the breaker by Stage C."); } frac = dir.ResetProgress; } }
                    else if (press) { if (dir.PowerOut || dir.FaultActive) hud.ShowToast("The monitor is dead"); else { state = S.Monitor; dir.SetMonitor(true); camIndex = Mathf.Clamp(camIndex, 0, camNames.Length - 1); SetMonCam(); player.Frozen = true; audio.Play2D("beep", 0.7f); hud.Static = 0.4f; } }
                    break;
                case "phone": if (press && !callPlayed) PlayCall(); break;
                case "locker": if (press) EnterLocker(ia); break;
                case "generator":
                    if ((dir.Phase == Mission.GoToGenerator || dir.Phase == Mission.Booting))
                    { if (held) { holding = true; frac = dir.BootProgress; if (dir.Boot(dt)) { } } }
                    else if (press) hud.ShowToast(dir.Dark ? "The generator is running" : "Not yet. Wait for the call.");
                    break;
                case "breaker":
                    if (press) { if (dir.ThrowBreaker()) { audio.Play2D("power", 0.9f); audio.Play2D("slam", 0.5f); hud.ShowToast("Power restored"); } else hud.ShowToast(dir.PowerFault == Fault.NeedBreaker ? "Wait for the reset to finish" : "Nothing to fix"); }
                    break;
                case "battery": if (press) { player.Batteries++; Take(ia); hud.ShowToast("Picked up a battery"); } break;
                case "glass": if (press) { player.Glasses++; Take(ia); hud.ShowToast("Picked up a glass"); } break;
                case "exit": if (press) { if (canLeave) BeginEnding(); else hud.ShowToast("It won't open until 6 AM."); } break;
            }
            return true;
        }

        void Take(Interactable ia) { ia.Taken = true; ia.gameObject.SetActive(false); audio.Play2D("click", 0.9f); }

        static System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, float>> CapsFor(string clip, string cap, float len)
        { var t = Content.Timed(clip, len); return t.Count > 0 ? t : Content.Chunks(cap, len); }

        void PlayCall()
        {
            callPlayed = true; callRinging = false; if (!customNight) Achievements.AddDistinct("calls", night); var info = Content.Nights[Mathf.Clamp(night - 1, 0, 4)];
            string clip = info.Call; if (customNight) clip = "phone1";
            float len = audio.Voice(clip, 1f); string cap = Content.Caption(clip, info.Caption);
            if (len <= 0f) { hud.Subtitle(cap, 6f); }
            else foreach (var c in CapsFor(clip, cap, len)) hud.Subtitle(c.Key, c.Value);
            if (dir.PowerBooted) objective = customNight ? "Survive until 6 AM." : info.Goal;
        }

        // ===== hiding =====================================================================================
        float lockerYaw; bool hidingUnseen = true; int hidingIndex;
        void EnterLocker(Interactable ia)
        {
            bool seen = false; for (int i = 0; i < 4; i++) if (world.Sees[i] || world.Seen[i] && views[i].Brain.Active) seen = true;
            hidingUnseen = !seen; hidingIndex = ia.Index; if (++lockerUses[ia.Index] >= 3) Achievements.Unlock("habit"); player.HideReturn = player.transform.position;
            Transform lk = diner.Lockers[ia.Index]; player.Cc.enabled = false;
            player.transform.position = new Vector3(lk.position.x, 0f, lk.position.z); lockerYaw = lk.eulerAngles.y; player.Yaw = lockerYaw;
            player.Hidden = true; player.HiddenIndex = ia.Index; player.Look(0, 0); state = S.Hiding; audio.Play2D("slam", 0.5f);
            hud.ShowToast(seen ? "They saw you go in..." : "Stay quiet.");
        }
        void ExitLocker()
        {
            player.Hidden = false; player.HiddenIndex = -1; player.transform.position = player.HideReturn; player.Cc.enabled = true; state = S.Playing; audio.Play2D("slam", 0.4f);
        }

        // ===== glass ======================================================================================
        void ThrowGlass()
        {
            player.Glasses--; var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); g.transform.localScale = Vector3.one * 0.12f;
            g.GetComponent<Renderer>().sharedMaterial = Mats.Lit(new Color(0.7f, 0.85f, 1f), 0.9f);
            g.transform.position = player.Eye + player.Cam.transform.forward * 0.5f; var rb = g.AddComponent<Rigidbody>(); rb.velocity = player.Cam.transform.forward * 11f + Vector3.up * 2f;
            g.AddComponent<GlassShot>().Owner = this; Destroy(g, 8f); audio.Play2D("swish", 0.4f, 1.4f);
        }
        public void GlassLanded(Vector3 pos)
        {
            Achievements.Unlock("cheers"); audio.PlayAt("glass", pos, 1f, 1f, 40f); world.Distraction = Perceiver.Map.Nearest(new V2(pos.x, pos.z)); distractT = 9f; hud.ShowToast("They heard that.");
        }

        // ===== events =====================================================================================
        void Handle(GameEvent e)
        {
            switch (e.Kind)
            {
                case EventKind.HourChanged: audio.Play2D("chime", 0.6f); hud.ShowToast(Content.Clock[Mathf.Clamp(e.A, 0, 6)]); if (dir.Cfg.Levels[3] > 0 && dir.Dark) { if (e.A >= 3) diner.Barricades[0].SetActive(true); if (e.A >= 4) diner.Barricades[1].SetActive(true); if (e.A == 3) hud.ShowToast("Something is blocking the kitchen door..."); } break;
                case EventKind.CurtainKnock: audio.PlayAt("knock", diner.Curtains[e.A].transform.position, 1f, 1f, 28f); break;
                case EventKind.CurtainBreak: if (diner.Vent != null && (customNight || night >= 2)) { diner.Vent.Open(); audio.PlayAt("slam", diner.Vent.transform.position, 0.8f, 0.8f, 30f); } diner.Curtains[e.A].Target = 1f; audio.PlayAt("swish", diner.Curtains[e.A].transform.position, 1f, 0.8f, 30f); hud.ShowToast(Content.CurtainNames[e.A] + " flew open!"); break;
                case EventKind.Released: { var v = views[e.A]; v.Bark(e.A == 0 ? "zayed2" : e.A == 1 ? "bonnie2" : "foxy1"); hud.Static = 0.15f; break; }
                case EventKind.PowerOut: if (e.A == 0) { audio.Play2D("power", 1f); hud.ShowToast("The power died."); diner.SetPowerOut(true); } else { audio.Play2D("power", 1f); diner.SetDark(true, 0.03f); diner.BreakerLight.enabled = true; hud.ShowToast("Power fault! Reset it at the monitor."); objective = "Hold E at the office monitor, wait, then throw the breaker by Stage C."; } break;
                case EventKind.BootComplete: Achievements.Unlock("lights"); audio.Play2D("power", 1f); diner.StartPowerUp(); hud.ShowToast("Power restored"); objective = (dir.Cfg.Levels[3] > 0) ? "Get back to the office." : (customNight ? "Survive until 6 AM." : Content.Nights[Mathf.Clamp(night - 1, 0, 4)].Goal); break;
                case EventKind.LightsOut: diner.SetLighting(Lighting.Out); diner.SetDark(true, 0.1f); bootYaw = player.Yaw; falconArmedYaw = true; objective = "Run. Do not look back."; audio.Play2D("power", 1f); diner.GeneratorLight.color = new Color(1f, 0.15f, 0.1f); hud.Flash = 0.6f; hud.FlashColor = Color.black; break;
                case EventKind.MissionStep:
                    if (e.A == 1) { objective = "The power is down. Boot the generator in the east hall (hold E)."; }
                    if (e.A == 4) { diner.SetDark(true, 0.1f); diner.BreakerLight.enabled = false; objective = "Survive until 6 AM."; }
                    break;
                case EventKind.FalconSpawn: StartFalconEntrance(); break;
                case EventKind.FalconVanish: Achievements.Unlock("eyes"); audio.Play2D("swish", 1f, 0.5f); hud.Static = 0.6f; hud.ShowToast("He's gone... for now."); break;
                case EventKind.FalconReturn: audio.Play2D("heart", 1f); hud.Static = 0.4f; break;
                case EventKind.DoorKnock: if (e.A == (int)Who.Falcon) Achievements.Unlock("door"); audio.PlayAt("knock", new Vector3(0, 1.4f, -1.2f), 1.1f, 1f, 30f); break;
                case EventKind.GoatCheck: audio.PlayAt("slam", diner.Lockers[Mathf.Clamp(e.A, 0, 2)].position, 0.9f, 0.7f, 30f); break;
                case EventKind.Lost: break;
                case EventKind.Caught: killer = (Who)e.A; BeginDeath(); break;
                case EventKind.NightWon: BeginWin(); break;
            }
        }

        // ===== per-frame sync =============================================================================
        void Sync(float dt)
        {
            for (int i = 0; i < 3; i++) { diner.Curtains[i].Target = dir.Curtains[i].Closed ? 0f : 1f; diner.Curtains[i].Strain = dir.Curtains[i].Closed ? dir.Curtains[i].Pressure : 0f; }
            diner.Door.Closed = dir.DoorClosed;
            views[0].Frozen = world.Seen[0];
            // footsteps and nearest threat -> audio fear
            float nearest = 99f;
            for (int i = 0; i < 4; i++)
            {
                var b = dir.Brains[i]; if (b.State == BState.Gone || b.State == BState.Dormant) continue;
                float d = Vector3.Distance(views[i].transform.position, player.transform.position);
                if (b.Active) nearest = Mathf.Min(nearest, d);
                if (b.Moving && b.Visible) { stepTimers[i] -= dt; if (stepTimers[i] <= 0f) { stepTimers[i] = b.State == BState.Chasing ? 0.28f : 0.6f; audio.PlayAt("step", views[i].transform.position, 0.9f, 0.7f + (i == 3 ? 0.4f : 0f), 30f); } }
            }
            float fear = Mathf.Clamp01(1f - nearest / 18f); if (dir.Dark) fear = Mathf.Max(fear, 0.25f);
            audio.SetFear(fear, dir.PowerOut ? 0.2f : (dir.Dark ? 0.5f : 1f)); fearNow = fear;
            // door/office knock cues for the Cat luring etc. are handled by events
        }
        float fearNow;

        // ===== monitor ======================================================================================
        void SetMonCam()
        {
            var t = diner.CamSpots[camNames[camIndex]]; monCam.transform.SetPositionAndRotation(t.position, t.rotation); monCam.enabled = true;
        }
        void MonitorTick(float dt)
        {
            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Escape)) { LeaveMonitor(); return; }
            if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) { camIndex = (camIndex + 1) % camNames.Length; SetMonCam(); hud.Static = 0.3f; audio.Play2D("beep", 0.5f); }
            if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) { camIndex = (camIndex + camNames.Length - 1) % camNames.Length; SetMonCam(); hud.Static = 0.3f; audio.Play2D("beep", 0.5f); }
            world.EyeContact = false; Perceiver.Fill(world, player, diner, views, bootYaw, false);
            dir.Tick(dt, world); foreach (var e in dir.Events) Handle(e);
            if (state == S.Monitor) { Sync(dt); if (dir.MonitorUp == false) LeaveMonitor(); }
        }
        void LeaveMonitor() { state = S.Playing; dir.SetMonitor(false); monCam.enabled = false; player.Frozen = false; audio.Play2D("beep", 0.5f); }

        // ===== death / win / ending ==========================================================================
        void BeginDeath()
        {
            hud.Letterbox = 0f;
            state = S.Dead; deadT = 0f; player.Frozen = true; monCam.enabled = false; Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            var v = views[(int)killer]; v.Scripted = true; audio.Play2D("scream", 1f, killer == Who.Falcon ? 0.7f : 1f); hud.Flash = 1f; hud.FlashColor = Color.white; v.Bark(killer == Who.Camel ? "zayed7" : killer == Who.Cat ? "bonnie4" : killer == Who.Goat ? "foxy4" : "falcon_guard");
            if (player.Hidden) { player.Hidden = false; player.Cc.enabled = true; }
        }
        void DeadTick(float dt)
        {
            deadT += dt; var v = views[(int)killer];
            Vector3 eye = player.Eye; Vector3 fwd = player.Cam.transform.forward; fwd.y = 0; fwd.Normalize();
            float lunge = Ease.OutCubic(deadT / 0.25f); float dist = Mathf.Lerp(3.2f, 0.95f, lunge);
            v.transform.position = new Vector3(eye.x, 0f, eye.z) + fwd * dist; v.transform.rotation = Quaternion.LookRotation(-fwd);
            player.Cam.transform.rotation = Quaternion.Slerp(player.Cam.transform.rotation, Quaternion.LookRotation((v.transform.position + Vector3.up * (killer == Who.Falcon ? 2.4f : 1.7f)) - eye), 1f - Mathf.Exp(-14f * dt));
            player.Cam.fieldOfView = Mathf.Lerp(72f, 55f, lunge); hud.Static = Mathf.Max(hud.Static, 0.2f);
            audio.SetFear(1f, 0f);
            if (deadT > 2.0f) hud.Fade = Mathf.Clamp01((deadT - 2f) * 2f);
        }

        void BeginWin()
        {
            state = S.Won; wonT = 0f; player.Frozen = true; monCam.enabled = false; audio.Play2D("chime", 1f);
            foreach (var v in views) if (v != null) v.gameObject.SetActive(false);
            diner.SetDark(false); diner.SetPowerOut(false); audio.StopVoice(); hud.ClearSubs();
            if (night < 5 || customNight) Save.UnlockNight(Mathf.Min(5, night + 1));
            if (dir.Power < 5f) Achievements.Unlock("fumes");
            if (dir.FaultsFixed >= 3) Achievements.Unlock("tech");
            if (!customNight && night == 1) Achievements.Unlock("first");
            if (!customNight && night == 5) { Achievements.Unlock("five"); if (dir.Sanity > 0.5f) Achievements.Unlock("sane"); }
            if (customNight) { bool all = true; foreach (int lv in custom) if (lv < 20) all = false; if (all) Achievements.Unlock("maxed"); }
        }
        void WonTick(float dt)
        {
            wonT += dt; hud.Fade = Mathf.Clamp01(wonT / 2f); audio.SetFear(0f, 0.3f);
            if (wonT > 5f)
            {
                if (customNight) { ShowMenu(); return; }
                if (Demo && night >= 2) { ShowMenu(); return; }
                if (night < 5) StartNight(night + 1, false);
                else { // Night 5 survived: the doors unlock. Walk out the front door.
                    state = S.Playing; hud.Fade = 0f; player.Frozen = false; canLeave = true; objective = "Night shift completed. Leave through the front door.";
                    foreach (var v in views) if (v != null) v.gameObject.SetActive(false);
                    Save.SetBeaten(); dirFinished = true; Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
                }
            }
        }
        bool dirFinished;

        void BeginEnding() { state = S.Ending; endT = 0f; endingStarted = false; player.Frozen = true; hud.ClearSubs(); }
        void EndingTick(float dt)
        {
            endT += dt; hud.Fade = Mathf.Clamp01(endT / 1.5f);
            if (endT > 2f && !endingStarted)
            {
                endingStarted = true; float len = audio.Voice(Content.EndingClip, 1f); string cap = Content.Caption(Content.EndingClip, "...it was me. I was the phone guy this whole time.");
                if (len > 0f) foreach (var c in CapsFor(Content.EndingClip, cap, len)) hud.Subtitle(c.Key, c.Value); else hud.Subtitle(cap, 8f);
                endLen = Mathf.Max(len, 8f) + 3f;
            }
            if (endingStarted && endT > 2f + endLen && !audio.VoiceBusy) { Achievements.Unlock("ending"); audio.Voice(Content.EndingFollowUp[1], 1f); endingStarted = false; endT = -100f; Invoke("ShowMenu", 6f); }
        }
        float endLen;

        // ===== drawing ======================================================================================
        void OnGUI()
        {
            if (hud == null) return;
            hud.Begin();
            switch (state)
            {
                case S.Menu: hud.Menu(MenuPick, Save.Night() > 1, Demo ? Mathf.Min(2, Save.Night()) : Save.Night(), Save.Beaten() && !Demo); hud.Overlays(0.25f, 0f); break;
                case S.Controls: hud.Controls(() => state = S.Menu); break;
                case S.Ach: ach.DrawScreen(hud, () => state = S.Menu); hud.Overlays(0.1f, 0f); break;
                case S.Custom: hud.Custom(custom, () => StartNight(5, true), () => state = S.Menu); break;
                case S.Card:
                    hud.Card(customNight ? "Custom Night" : Content.NightTitles[Mathf.Clamp(night - 1, 0, 4)], "12 AM"); break;
                case S.Playing: case S.Hiding:
                    hud.Crosshair(promptText != null); if (promptText != null) hud.Prompt(promptText, promptHold);
                    hud.Bars(player.Stamina / 100f, dir.Battery / 100f, player.Batteries, player.Glasses, Content.Clock[Mathf.Clamp(dir.Hour, 0, 6)], customNight ? "Custom Night" : Content.NightTitles[Mathf.Clamp(night - 1, 0, 4)], dir.Power / 100f, true, dir.Sanity, dir.Dark);
                    hud.Objective(dirFinished && canLeave ? objective : objective);
                    hud.Subtitles(); hud.Overlays(fearNow, Mathf.Clamp01(1f - dir.Sanity)); break;
                case S.Monitor:
                    hud.MonitorFrame(rt, camNames[camIndex], camNames, camIndex, i => { camIndex = i; SetMonCam(); hud.Static = 0.3f; }, dir.Power / 100f, Content.Clock[Mathf.Clamp(dir.Hour, 0, 6)]);
                    hud.Subtitles(); hud.Overlays(0.2f, 0f); break;
                case S.Dead:
                    hud.Overlays(1f, 0f); if (deadT > 2.4f) hud.GameOver(killer == Who.Falcon ? "The Falcon found you." : "Caught by " + killer + ".", () => StartNight(night, customNight), ShowMenu); break;
                case S.Won: hud.Card("6 AM", customNight ? "You survived the custom night." : Content.NightTitles[Mathf.Clamp(night - 1, 0, 4)] + " complete.", Mathf.Clamp01(wonT / 1.5f)); break;
                case S.Pause: hud.Pause(() => { state = resume; Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }, ShowMenu); break;
                case S.Ending: hud.Overlays(0.3f, 0f); hud.Subtitles(); break;
                case S.Cutscene: hud.Subtitles(); hud.Overlays(fearNow, 0f); if (csT > 0.8f && csT < csDur - 0.6f) hud.Shadow("[Space] skip", new Rect(hud.W - 330, Hud.H - 62, 300, 30), new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleRight }, new Color(1, 1, 1, 0.55f)); break;
            }
            if (Demo && state == S.Menu) hud.Shadow("DEMO", new Rect(hud.W - 260, 40, 220, 70), new GUIStyle(GUI.skin.label) { fontSize = 54, alignment = TextAnchor.MiddleRight, fontStyle = FontStyle.Bold }, new Color(1f, 0.82f, 0.25f));
            ach.DrawToast(hud);
        }

        void MenuPick(string s)
        {
            switch (s)
            {
                case "new": Save.Reset(); StartNight(1, false); break;
                case "continue": StartNight(Demo ? Mathf.Min(2, Save.Night()) : Save.Night(), false); break;
                case "custom": state = S.Custom; break;
                case "controls": state = S.Controls; break;
                case "achievements": ach.ScreenT = 0f; state = S.Ach; break;
                case "quit": Application.Quit(); break;
            }
        }
    }

    /// <summary>Thrown glass: reports where it lands so the AI can investigate.</summary>
    public sealed class GlassShot : MonoBehaviour
    {
        public GameFlow Owner; bool done;
        void OnCollisionEnter(Collision c) { if (done) return; done = true; Owner.GlassLanded(transform.position); Destroy(gameObject); }
    }

    public static class Save
    {
        public static int Night() { try { return Mathf.Clamp(PlayerPrefs.GetInt("fnaz_night", 1), 1, 5); } catch { return 1; } }
        public static void UnlockNight(int n) { try { if (n > Night()) { PlayerPrefs.SetInt("fnaz_night", n); PlayerPrefs.Save(); } } catch { } }
        public static bool Beaten() { try { return PlayerPrefs.GetInt("fnaz_beaten", 0) == 1; } catch { return false; } }
        public static void SetBeaten() { try { PlayerPrefs.SetInt("fnaz_beaten", 1); PlayerPrefs.Save(); } catch { } }
        public static void Reset() { try { PlayerPrefs.SetInt("fnaz_night", 1); PlayerPrefs.Save(); } catch { } }
    }
}
