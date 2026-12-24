using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static Cay.InkUI;
namespace Cay
{
    public partial class CayGame : MonoBehaviour
    {
        public CayBook book;
        public Profile p { get; private set; }
        public Duel duel { get; private set; }
        public Page page { get; private set; }
        public bool scoped { get; private set; }
        public int mission;
        Camera cam;
        InkUI u;
        Island island;
        Feedback fx;
        Transform bus;
        float age, zoom, kick, shake, still, steps, viewX;
        Vector2 aim;
        int pointer = -1, trigger = -1;
        Vector2 last, start;
        bool entering;
        float distance, downTime, move;
        ActionZone held;
        int coins, drop;
        bool revealed;
        float chestTime;
        Transform NewBus()
        {
            if (bus) Destroy(bus.gameObject);
            bus = new GameObject("Sound and particles").transform; bus.SetParent(transform); return bus;
        }
        void Awake()
        {
            Canvas.willRenderCanvases += UpdateThreatLine;
            cam = Camera.main; p = Profile.Read(); mission = p.stage - 1;
            fx = new Feedback(book, p, NewBus()); u = new InkUI(book, cam);
            ApplyOrientation(); Quality(); Home();
        }
#if UNITY_ANDROID && !UNITY_EDITOR
        Accelerometer rotationSensor;
        bool enabledSensor, naturalLandscape;
        ScreenOrientation pendingRotation;
        float stableSince;

        void TrackRotation()
        {
            if (p.orientation != 0 || rotationSensor == null || !rotationSensor.enabled) return;
            // Raw Android coordinates stay in the device's natural frame even after a turn.
            Vector3 g = rotationSensor.acceleration.ReadUnprocessedValue();
            if (naturalLandscape) g = new Vector3(g.y, -g.x, g.z);
            float x = Mathf.Abs(g.x), y = Mathf.Abs(g.y);
            // Reject shakes, a flat device and ambiguous diagonal poses.
            if (g.sqrMagnitude < 48 || g.sqrMagnitude > 169 || Mathf.Max(x, y) < 5 ||
                Mathf.Abs(x - y) < 1.6f || (y > x && g.y < 0))
            {
                pendingRotation = default;
                return;
            }
            var target = y > x ? ScreenOrientation.Portrait :
                g.x > 0 ? ScreenOrientation.LandscapeLeft : ScreenOrientation.LandscapeRight;
            if (pendingRotation != target)
            {
                pendingRotation = target;
                stableSince = Time.unscaledTime;
            }
            else if (Time.unscaledTime - stableSince >= .2f && Screen.orientation != target)
            {
                Screen.orientation = target;
                stableSince = Time.unscaledTime;
            }
        }

        void ReleaseRotationSensor()
        {
            if (enabledSensor && rotationSensor != null && rotationSensor.added)
                InputSystem.DisableDevice(rotationSensor);
        }
#endif
        void ApplyOrientation()
        {
#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
#if UNITY_ANDROID
            // GameActivity can retain its initial orientation after AutoRotation is requested.
            pendingRotation = default;
            if (rotationSensor == null && Accelerometer.current != null)
            {
                rotationSensor = Accelerometer.current;
                using var manager = UnityEngine.Android.AndroidApplication.currentActivity.Call<AndroidJavaObject>("getWindowManager");
                using var display = manager.Call<AndroidJavaObject>("getDefaultDisplay");
                bool quarterTurn = (display.Call<int>("getRotation") & 1) != 0;
                naturalLandscape = (Screen.width > Screen.height) != quarterTurn;
            }
            if (rotationSensor != null)
            {
                if (p.orientation == 0 && !rotationSensor.enabled)
                {
                    InputSystem.EnableDevice(rotationSensor);
                    enabledSensor = true;
                }
                else if (p.orientation != 0 && enabledSensor)
                {
                    InputSystem.DisableDevice(rotationSensor);
                    enabledSensor = false;
                }
            }
#endif
            Screen.autorotateToPortrait=true;
            Screen.autorotateToLandscapeLeft=true;
            Screen.autorotateToLandscapeRight=true;
            Screen.autorotateToPortraitUpsideDown=false;
            Screen.orientation=p.orientation switch{
                1=>ScreenOrientation.Portrait,
                2=>Screen.orientation==ScreenOrientation.LandscapeRight?ScreenOrientation.LandscapeRight:ScreenOrientation.LandscapeLeft,
                _=>ScreenOrientation.AutoRotation
            };
#endif
        }
        void Quality()
        {
            Application.targetFrameRate = p.high ? 60 : 30;
            QualitySettings.vSyncCount = 0;
            var asset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (asset) { asset.renderScale = p.high ? 1 : .75f; asset.shadowDistance = p.high ? 36 : 15; }
        }
        void OnDestroy()
        {
            Canvas.willRenderCanvases -= UpdateThreatLine;
#if UNITY_ANDROID && !UNITY_EDITOR
            ReleaseRotationSensor();
#endif
            Time.timeScale = 1; if (aperture) Destroy(aperture); if (glow) Destroy(glow);
        }
        void OnApplicationPause(bool paused)
        {
            if (paused && page == Page.Match && duel.phase != Phase.Finish) Go(Page.Pause);
        }
        void Back()
        {
            switch (page)
            {
                case Page.Match: if (scoped) scoped = false; else if (duel.phase != Phase.Finish) Go(Page.Pause); break;
                case Page.Settings: Go(fromSettings); break;
                case Page.Reset: Go(Page.Settings); break;
                case Page.Confirm: Go(offer >= 6 ? Page.Crew : Page.Store); break;
                case Page.Pause: Go(Page.Match); break;
                case Page.Chest: if (!revealed) Reveal(); else Home(); break;
                default: Home(); break;
            }
        }
        void CancelPress()
        {
            if (held != null) held.down = false; held = null; pointer = trigger = -1; move = 0; still = 0;
        }
        void Go(Page next)
        {
            CancelPress(); page = next; age = 0;
            Time.timeScale = page == Page.Pause || page == Page.Settings && fromSettings == Page.Pause ? 0 : 1;
            if (next == Page.Home)
            {
                island?.Dispose(); island = null; duel = null; scoped = false; fx.Music("menu");
            }
            Draw();
        }
        Inspection preview;
        void Draw()
        {
            preview?.Close();
            preview = null;
            u.Clear();
            if (u.Wide && WidePage()) return;
            switch (page)
            {
                case Page.Home: Landing(); break;
                case Page.Campaign: Campaign(); break;
                case Page.Armory: Gear(false); break;
                case Page.Store: Gear(true); break;
                case Page.Crew: Crew(); break;
                case Page.Settings: Settings(); break;
                case Page.Reset: ResetPanel(); break;
                case Page.Confirm: Confirm(); break;
                case Page.Match: Hud(); break;
                case Page.Pause: Paused(); break;
                case Page.Results: Results(); break;
                case Page.Chest: Prize(); break;
            }
        }
        public void StartBattle()
        {
            island?.Dispose(); island = new Island(book); duel = new Duel(book, p, mission, Random.Range(1, 100000));
            island.Battle(p, duel);
            duel.changed = PhaseChange; duel.impact = Impact; duel.pickup = Pickup; duel.fire = Fire;
            duel.splashImpact = (block, point) => island.Damage(block, point, true);
            reloadDelay = 0; scoped = false; zoom = kick = shake = viewX = 0; hp = duel.player.health; enemyHp = duel.enemy.health;
            aim = new Vector2(0, 1.23f); Go(Page.Match); PhaseChange(Phase.Intro); PoseActors(.01f); CameraStep(.01f);
        }
        void PhaseChange(Phase phase)
        {
            scoped = false;
            if (phase != Phase.Defense) CancelPress(); // Keep a held dodge through the warning.
            popupTime = 0;
            fx.Music(phase == Phase.Defense || phase == Phase.Hide ? "danger" : "duel");
            if (phase == Phase.Attack) aim = new Vector2(duel.enemy.x * .67f - .39f, 1.15f);
            if (phase == Phase.Finish)
            {
                fx.Music(duel.Won ? "win" : "lose", false);
                if (duel.Won) { p.Victory(mission, book); fx.Emit(6, new Vector3(.6f, 1.6f, 1.3f), .6f); }
                Draw();
            }
        }
        float reloadDelay;
        void Fire(bool local)
        {
            int n = local ? p.rifle : duel.enemyRifle;
            var performer = local ? island.scout : island.rival;
            float impulse = book.combat.recoil[n] / .08f;
            performer.Sight(new Vector3(duel.ShotPoint.x, duel.ShotPoint.y, local ? Duel.Distance : 0));
            performer.Fire(impulse);
            performer.Align(0);
            fx.Emit(0, performer.Muzzle, .3f * Mathf.Sqrt(impulse)); fx.Sfx(n == 2 ? "cannon" : "rifle", .79f, n == 1 ? 1.3f : 1); fx.Sfx("bolt", .39f);
            if (local)
            {
                kick = book.combat.recoil[n];
                if (duel.gun.reload > 0) reloadDelay = .17f;
            }
        }
        void Impact(bool home, Vector2 pt, Hit hit, int dealt, Barrier block)
        {
            Vector3 pos = new Vector3(pt.x, pt.y, home ? 0 : Duel.Distance);
            if (block != null) { island.Damage(block, pt, false, duel.ImpactScale); pos.z = block.Z; }
            bool blast = hit == Hit.Blast;
            if (blast) { fx.Emit(4, pos, .36f); fx.Sfx("boom", .92f); shake = .12f; fx.Buzz(); }
            else if (block != null)
            {
                bool wood = block.kind == Prop.Crate;
                fx.Sfx(wood ? "wood" : "tap", .56f * duel.ImpactScale, wood ? 1.14f : .72f);
                if (block.hp == 0)
                {
                    fx.Sfx(wood ? "rustle" : "debris", .63f, wood ? .83f : .68f);
                    if (!wood) fx.Sfx("boom", .21f, 1.45f);
                    shake = .045f;
                }
            }
            else if (hit == Hit.Miss) { fx.Emit(3, new Vector3(pt.x, 0, pos.z + 1), .23f); fx.Sfx("tap", .3f); }
            var victim = home ? duel.player : duel.enemy;
            bool guarded = victim.absorbed > 0;
            bool fatal = victim.health <= 0;
            bool heavy = dealt >= book.combat.heavyHit;
            if (dealt > 0 || guarded)
            {
                if (!fatal) (home ? island.scout : island.rival).Pose("Hit Reaction", guarded ? .085f : .04f, blast ? .32f : guarded ? .11f : heavy ? .24f : .145f);
                if (!blast) fx.Emit(1, pos, (guarded ? .13f : heavy ? .29f : .21f) * duel.ImpactScale);
                fx.Sfx(guarded ? "tap" : "ping", guarded ? .5f : .28f, guarded ? 1.6f : hit == Hit.Head ? 1.4f : 1);
                if (home) { shake = blast ? .12f : heavy ? .095f : .05f; fx.Buzz(); }
            }
            string caption = dealt > 0 || guarded ? (fatal ? "K.O.  " : guarded ? (hit == Hit.Head ? "HELMET  " : "ARMOR  ") : hit == Hit.Head ? "HEADSHOT  " : hit == Hit.Graze ? "GRAZE  " : hit == Hit.Critical ? "CRITICAL  " : blast ? "BLAST  " : "HIT  ") + "-" + dealt :
             block != null ? (block.hp <= 0 ? "DESTROYED" : "COVER   " + block.hp) : home ? "DODGED" : "MISS";
            Popup(caption, home ? Red : Gold, hit == Hit.Head || hit == Hit.Critical ? 3 : blast ? 1 : home && hit == Hit.Miss ? 5 : -1);
        }
        void Pickup(int amount, float x)
        {
            p.Collect(amount); island.Collect(x); fx.Emit(5, new Vector3(x, .6f, -.42f), .35f); fx.Sfx("ping", .45f, 1.2f); Popup("+$" + amount, Mint, -1);
        }
        void OpenChest()
        {
            if (!p.Open(out coins, out drop)) return;
            island?.Dispose(); island = new Island(book); duel = null;
            island.chest = island.Put("Reward chest", 0, 0, 0, 1.52f, 163); island.hinge = island.chest.Find("Hinge");
            for (int i = -1; i <= 1; i++)
            {
                var cash = island.Put("Cash bundle", 0, 0, 0, 1);
                cash.SetParent(island.chest, false);
                cash.localPosition = new Vector3(i * .27f, .335f, .01f); cash.localScale = new Vector3(.38f, .29f, .59f);
                cash.localRotation = Quaternion.Euler(0, i * 9, 0);
            }
            chestTime = 0; revealed = false; fx.Sfx("rustle"); Go(Page.Chest); ChestStep(0);
        }
        void Reveal()
        {
            if (revealed) return; revealed = true; chestTime = Mathf.Max(chestTime, 1.4f);
            fx.Music("prize", false); fx.Sfx("ping"); fx.Emit(5, new Vector3(0, 1, 0), .9f);
            Draw();
        }
        void ChestStep(float dt)
        {
            chestTime += dt; float t = chestTime;
            float opening = Mathf.SmoothStep(0, 1, (t - .75f) * 2.8f);
            island.chest.rotation = Quaternion.Euler(0, 163 + Mathf.Sin(t * 36) * 5 * Mathf.Clamp01(1 - t), 0);
            island.hinge.localRotation = Quaternion.Euler(-103 * opening, 0, 0);
            island.chest.position = Vector3.up * (Mathf.Sin(opening * Mathf.PI) * .19f);
            cam.fieldOfView = u.Wide ? 36 : 42; cam.transform.position = new Vector3(0, 1.88f, -4.9f + .65f * Mathf.Clamp01(t));
            cam.transform.LookAt(new Vector3(u.Wide && revealed ? .91f : 0, .93f, 0));
            if (!revealed && t >= 1.12f) Reveal();
            if (revealed) counter.text = "+$" + Mathf.RoundToInt(coins * Mathf.Clamp01((t - 1) * 3));
        }
        void Update()
        {
            float dt = Time.deltaTime;
#if UNITY_ANDROID && !UNITY_EDITOR
            TrackRotation();
#endif
            if (u.Layout(cam))
            {
                // A resize is not navigation. Keep the duel, pointer ownership and reward timeline.
                if (held != null) CancelPress();
                else if (pointer >= 0) rebase = true;
                Draw();
                if (page == Page.Results || page == Page.Pause) CameraStep(0);
            }
            age += Time.unscaledDeltaTime; u.Animate(age); fx.Tick();
            ReadInput();
            if (page != Page.Match && island != null) island.Tick();
            if (page == Page.Chest) ChestStep(dt);
            if (page == Page.Results && duel.Won) counter.text = "+$" + Mathf.RoundToInt(book.missions[mission].reward * Mathf.Clamp01(age * 1.65f));
            if (page != Page.Match || dt <= 0) return;
            dt = Time.deltaTime; if (dt <= 0) return;
            if (scoped)
            {
                still = pointer < 0 && trigger < 0 && duel.gun.reload <= 0 ? still + dt : 0;
                if (!p.sticky && still > 1.15f) scoped = false;
            }
            duel.Tick(dt, move); island.Tick(); PoseActors(dt); CameraStep(dt); HudStep(dt);
            float speed = Mathf.Abs(duel.player.speed);
            if (speed < .1f) steps = 0;
            else if ((steps -= dt * speed / Footwork.CycleLength(speed)) <= 0)
            {
                steps += .5f;
                fx.Sfx("step", .36f);
            }
            if (duel.phase == Phase.Finish && duel.left <= 0) Go(Page.Results);
        }
        void LateUpdate()
        {
            preview?.Tick();
        }
        void PoseActors(float dt)
        {
            bool finish = duel.phase == Phase.Finish;
            if (reloadDelay > 0 && (reloadDelay -= dt) <= 0 && duel.gun.reload > 0 && !finish)
            {
                fx.Sfx("reload"); island.scout.Pose("Reloading", .08f, duel.gun.reload);
            }
            island.scout.Sight(duel.phase == Phase.Attack && duel.gun.reload <= 0 ? new Vector3(aim.x, aim.y + kick, Duel.Distance) : null);
            bool aiming = duel.phase == Phase.Defense || (duel.phase == Phase.Hide && duel.left <= .25f);
            island.rival.Sight(aiming ? new Vector3(duel.mark.x, duel.mark.y, 0) : null);
            island.scout.Update(duel.player, false, finish, duel.phase == Phase.Attack, dt);
            island.rival.Update(duel.enemy, true, finish, aiming, dt);
        }
        void CameraStep(float dt)
        {
            var t = cam.transform; var phase = duel.phase; float x = duel.player.x;
            viewX = Mathf.Lerp(viewX, x, 1 - Mathf.Exp(-12 * dt));
            zoom = Mathf.Lerp(zoom, scoped ? 1 : 0, 1 - Mathf.Exp(-17 * dt));
            if (scoped && zoom > .97f) zoom = 1;
            bool dodge = phase == Phase.Hide || phase == Phase.Defense;
            float intro = phase == Phase.Intro ? Mathf.SmoothStep(0, 1, duel.left / 2.1f) : 0;
            var pos = new Vector3(viewX + (dodge ? 0 : .55f), dodge ? 3.15f : 2.1f, -4.45f) + intro * new Vector3(-1, 1.8f, -2);
            var focus = new Vector3(viewX * .88f, dodge ? .92f : 1.36f, 2.9f);
            float fov = u.Wide ? (dodge ? 44 : 39) : dodge ? 56 : 49;
            if (phase == Phase.Finish)
            {
                float u = Mathf.SmoothStep(0, 1, (2.25f - duel.left) * .82f);
                float angle = Mathf.Lerp(-12, 164, u) * Mathf.Deg2Rad * (x > 1 ? -1 : 1);
                pos = new Vector3(x + Mathf.Sin(angle) * 3.45f, 1.46f + Mathf.SmoothStep(0, duel.Won ? .85f : 1.5f, u), -Mathf.Cos(angle) * 3.45f);
                focus = new Vector3(x, duel.Won ? 1.18f : .46f, 0); fov = this.u.Wide ? 42 : 46;
                if (this.u.Wide)
                {
                    // Reserve room for the result card during the final part of the orbit.
                    var right = Vector3.Cross(Vector3.up, focus - pos).normalized;
                    focus += right * (u * Mathf.Clamp((this.u.screenCenter.x - W + 440) / H, .05f, .3f) * 2.8f);
                }
            }
            var target = new Vector3(aim.x, aim.y + kick, Duel.Distance);
            var sight = (target - duel.Origin(false)).normalized;
            var scopePos = target - sight * 7.35f;
            kick = Mathf.MoveTowards(kick, 0, dt * .69f);
            shake = Mathf.MoveTowards(shake, 0, dt);
            var rotation = Quaternion.Slerp(Quaternion.LookRotation(focus - pos), Quaternion.LookRotation(sight), zoom);
            var goal = Vector3.Lerp(pos, scopePos, zoom);
            // Pass over the near course during the short scope transition.
            if (phase == Phase.Attack && zoom > .01f && zoom < 1) goal.y += Mathf.SmoothStep(0, .93f, Mathf.Clamp01(1 - Mathf.Abs(goal.z - .88f) / 4));
            if (p.shake && shake > 0) goal += Random.insideUnitSphere * shake * .23f;
            float smooth = dt == 0 || phase == Phase.Intro && duel.left > 2.04f || zoom > .025f ? 1 : 1 - Mathf.Exp(-11 * dt);
            t.position = Vector3.Lerp(t.position, goal, smooth); t.rotation = Quaternion.Slerp(t.rotation, rotation, smooth);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, Mathf.Lerp(fov, ScopeFov, zoom), smooth);
        }
    }
}
