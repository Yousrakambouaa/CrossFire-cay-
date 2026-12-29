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
        CombatVfx visuals;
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
            bus = new GameObject("Sound and particles").transform;
            bus.SetParent(transform);
            visuals = bus.gameObject.AddComponent<CombatVfx>();
            visuals.Initialize(book, p, cam);
            return bus;
        }
        void Awake()
        {
            Canvas.willRenderCanvases += UpdateThreatLine;
            cam = Camera.main; p = Profile.Read(); mission = Mathf.Max(0, p.selectedContract - 1);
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
            preview?.Close();
            Canvas.willRenderCanvases -= UpdateThreatLine;
#if UNITY_ANDROID && !UNITY_EDITOR
            ReleaseRotationSensor();
#endif
            Time.timeScale = 1; if (aperture) Destroy(aperture); if (glow) Destroy(glow);
        }
        void OnApplicationPause(bool paused)
        {
            if (paused && page == Page.Match && duel.phase != Phase.Finish && duel.phase != Phase.Flight) Go(Page.Pause);
        }
        void Back()
        {
            switch (page)
            {
                case Page.Campaign: if (contractsOpen) { contractsOpen = false; Draw(); } else Home(); break;
                case Page.Match: if (scoped) scoped = false; else if (duel.phase != Phase.Finish && duel.phase != Phase.Flight) Go(Page.Pause); break;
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
            if (next != Page.Crew) deployedAt = -1;
            if (next == Page.Campaign)
            {
                contractsOpen = false;
                campaignArena = CayBook.Arena(mission);
            }
            if (page == Page.Campaign && next != Page.Campaign) CloseOperations();
            CancelPress(); page = next; age = 0;
            Time.timeScale = page == Page.Pause || page == Page.Settings && fromSettings == Page.Pause ? 0 : 1;
            if (next == Page.Home)
            {
                visuals.Clear();
                island?.Dispose(); island = null; duel = null; scoped = false; fx.Music("menu");
            }
            Draw();
            if (next == Page.Results && duel.Won)
            {
                victoryFade = counter.transform.parent.gameObject.AddComponent<CanvasGroup>();
                victoryFade.alpha = 0;
            }
        }
        Inspection preview;
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
        Text frameStats;
        string frameReading = "-- FPS   -- ms";
        double sampleStart;
        int sampleFrames;
        bool levelPicker;

        void SampleFrames()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            if (sampleStart == 0) { sampleStart = now; return; }
            sampleFrames++;
            double elapsed = now - sampleStart;
            if (elapsed < .5) return;
            frameReading = $"{sampleFrames / elapsed:0} FPS   {elapsed * 1000 / sampleFrames:0.0} ms";
            frameStats.text = frameReading;
            sampleStart = now;
            sampleFrames = 0;
        }

        void Draw()
        {
            if (page == Page.Home && levelPicker)
            {
                u.Clear();
                u.Flood(Ink);
                u.Button("BACK", X, 47, 130, 42, () => { levelPicker = false; Draw(); }, 1);
                int columns = u.Wide ? 3 : 2;
                int rows = (book.missions.Length + columns - 1) / columns;
                float width = Mathf.Min(220, (W - 16) / columns);
                float height = Mathf.Min(65, (H - 88) / rows);
                for (int i = 0; i < book.missions.Length; i++)
                {
                    int id = i;
                    float x = X + (i % columns - (columns - 1) * .5f) * width;
                    float y = (H + 66 - rows * height) * .5f + (i / columns + .5f) * height;
                    u.Button($"{i + 1}. {book.missions[i].title}", x, y, width - 8, height - 9,
                        () => { levelPicker = false; mission = id; StartBattle(); }, 3, 16);
                }
            }
            else
            {
                DrawPage();
                if (page == Page.Home)
                    u.Button("LEVELS", u.Wide ? X : 240, 42, 120, 42, () => { levelPicker = true; Draw(); }, 1);
            }
            float statsY = u.Wide && page == Page.Match ? 59 : 9;
            u.Box(X, statsY, 142, 18, new Color(0, 0, 0, .8f));
            frameStats = u.Label(frameReading, X, statsY, 142, 18, 13, White);
        }

        void DrawPage()
#else
        void Draw()
#endif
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
            visuals.Clear();
            island?.Dispose(); island = new Island(book, CayBook.Arena(mission)); duel = new Duel(book, p, mission, Random.Range(1, 100000));
            island.Battle(p, duel);
            duel.changed = PhaseChange; duel.impact = Impact; duel.pickup = Pickup; duel.fire = Fire;
            duel.splashImpact = (block, point) => DamageCover(block, point, true, .75f);
            reloadDelay = 0; scoped = false; zoom = kick = shake = viewX = 0; hp = duel.player.health; enemyHp = duel.enemy.health;
            aim = new Vector2(0, 1.23f); Go(Page.Match); PhaseChange(Phase.Intro); PoseActors(.01f); CameraStep(.01f);
        }
        void PhaseChange(Phase phase)
        {
            scoped = false;
            if (phase != Phase.Defense) CancelPress(); // Keep a held dodge through the warning.
            popupTime = 0;
            if (phase == Phase.Flight)
            {
                Time.timeScale = .065f;
                island.rival.anim.speed = 0;
                reloadDelay = kick = shake = zoom = 0;
                Draw();
                return;
            }
            var music = book.arenaMusic;
            int arena = CayBook.Arena(mission);
            if (music != null && arena < music.Length && music[arena]) fx.Music(music[arena]);
            else fx.Music(phase == Phase.Defense || phase == Phase.Hide ? "danger" : "duel");
            if (phase == Phase.Attack) aim = new Vector2(duel.enemy.x * .67f - .39f, 1.15f);
            if (phase == Phase.Finish)
            {
                if (duel.Won)
                {
                    BeginFinish();
                }
                else fx.Music("lose", false);
                Draw();
            }
        }
        Vector3 shotCamera;
        Quaternion shotRotation;
        float shotFov, finishSide;
        CanvasGroup victoryFade;

        void BeginFinish()
        {
            if (round)
            {
                FollowShot(1);
                round.gameObject.SetActive(false);
                Destroy(round.gameObject);
            }
            island.rival.anim.speed = 1;
            shotCamera = cam.transform.position;
            shotRotation = cam.transform.rotation;
            shotFov = cam.fieldOfView;
            finishSide = duel.enemy.x > 0 ? -1 : 1;
            reloadDelay = kick = shake = zoom = 0;
            Time.timeScale = .28f;
            fx.Sfx("bolt", .47f, .68f);
        }

        // The duel clock advances in real seconds while the actors and impact
        // simulation ease back to normal speed. Track the animated fall after pose evaluation.
        void FinishCamera()
        {
            float elapsed = Duel.VictorySeconds - duel.left;
            float travel = Mathf.SmoothStep(0, 1, elapsed / 1.31f);
            float settle = Mathf.SmoothStep(0, 1, (elapsed - 1.15f) / 1.1f);
            if (page == Page.Match)
                Time.timeScale = Mathf.SmoothStep(.28f, 1, (elapsed - .22f) / .7f);
            var enemy = island.rival;
            Vector3 basePoint = enemy.root.position;
            Vector3 focus = Vector3.Lerp(basePoint + Vector3.up * .56f, enemy.head.position, .63f);
            float distance = u.Wide ? 2.65f : Mathf.Max(3.55f, 2.06f / cam.aspect);
            var endpoint = basePoint + new Vector3(finishSide * distance, 1.36f + .72f * settle, .12f + .58f * settle);
            var start = shotCamera;
            var position = Vector3.Lerp(start, endpoint, travel);
            position.y += Mathf.Sin(travel * Mathf.PI) * 1.5f;
            var facing = Quaternion.LookRotation(focus - position);
            facing = Quaternion.Slerp(shotRotation, facing, Mathf.SmoothStep(0, 1, elapsed / .43f));
            float fov = Mathf.Lerp(shotFov, (u.Wide ? 40 : 49) + 5 * settle, travel);
            ReturnToWinner(elapsed, position, facing, fov);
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
            bool launch = duel.phase == Phase.Flight;
            if (launch) Launch(performer.Muzzle);
            float power = local ? p.Power(book, n) : book.items[n].power;
            visuals.Fire(performer, Mathf.Clamp(Mathf.Sqrt(power / book.items[0].power), .8f, 1.4f), launch);
            fx.Sfx(n == 2 ? "cannon" : "rifle", .79f, n == 1 ? 1.3f : 1); fx.Sfx("bolt", .39f);
            if (local && !launch)
            {
                kick = book.combat.recoil[n];
                if (duel.gun.reload > 0) reloadDelay = .17f;
            }
        }
        void DamageCover(Barrier block, Vector3 point, bool secondary, float intensity)
        {
            visuals.Cover(block, point, intensity, secondary);
            island.Damage(block, point, secondary, intensity, visuals.Detailed(point), visuals);
        }
        void Impact(bool home, Vector3 pos, Hit hit, int dealt, Barrier block)
        {
            if (block != null) DamageCover(block, pos, false, duel.ImpactScale);
            bool blast = hit == Hit.Blast;
            if (blast) { fx.Sfx("boom", .92f); shake = .12f; fx.Buzz(); }
            else if (block != null)
            {
                if (block.Soft)
                    fx.Sfx("rustle",block.hp==0 ? .73f : .49f,block.kind==Prop.Bags ? .82f : 1.14f);
                else
                {
                    bool wood = block.Wood;
                    fx.Sfx(wood ? "wood" : "tap", .56f * duel.ImpactScale, wood ? 1.14f : .72f);
                    if (block.hp == 0)
                    {
                        fx.Sfx(wood ? "rustle" : "debris", .63f, wood ? .83f : .68f);
                        if (block.kind == Prop.Wall) fx.Sfx("boom", .21f, 1.45f);
                        shake = .045f;
                    }
                }
            }
            else if (hit == Hit.Miss && island.SandHit(duel.Origin(home), pos, out var sand))
            {
                if (CayBook.Arena(mission) >= 3) visuals.Pavement(sand, duel.ImpactScale);
                else visuals.Sand(sand, duel.ImpactScale, CayBook.Arena(mission)==2);
                island.SandBurst(sand, duel.ImpactScale, visuals.Detailed(sand));
                fx.Sfx("tap", .3f);
            }
            var victim = home ? duel.player : duel.enemy;
            bool guarded = victim.absorbed > 0;
            bool fatal = victim.health <= 0;
            bool heavy = dealt >= book.combat.heavyHit;
            if (fatal && !home) fx.Sfx("ping", .56f, .77f);
            if (dealt > 0 || guarded)
            {
                if (!fatal) (home ? island.scout : island.rival).Pose("Hit Reaction", guarded ? .085f : .04f, blast ? .32f : guarded ? .11f : heavy ? .24f : .145f);
                if (!blast)
                {
                    var actor = home ? island.scout : island.rival;
                    var bone = actor.ImpactBone(victim, pos, hit);
                    pos = duel.phase == Phase.Flight ? arrivalPoint : actor.Contact(victim, pos, hit);
                    visuals.HitActor(pos, (duel.Origin(home) - pos).normalized, guarded,
                        hit == Hit.Head || hit == Hit.Critical, fatal, duel.ImpactScale, bone);
                }
                if (!fatal) fx.Sfx(guarded ? "tap" : "ping", guarded ? .5f : .28f, guarded ? 1.6f : hit == Hit.Head ? 1.4f : 1);
                if (home) { shake = blast ? .12f : heavy ? .095f : .05f; fx.Buzz(); }
            }
            string caption = dealt > 0 || guarded ? (fatal ? "K.O.  " : guarded ? (hit == Hit.Head ? "HELMET  " : "ARMOR  ") : hit == Hit.Head ? "HEADSHOT  " : hit == Hit.Graze ? "GRAZE  " : hit == Hit.Critical ? "CRITICAL  " : blast ? "BLAST  " : "HIT  ") + "-" + dealt :
             block != null ? (block.hp <= 0 ? "DESTROYED" : "COVER   " + block.hp) : home ? "DODGED" : "MISS";
            Popup(caption, home ? Red : Gold);
        }
        void Pickup(int amount, float x)
        {
            p.Collect(amount); visuals.Reward(island.Collect(x), .24f); fx.Sfx("ping", .45f, 1.2f); Popup("+$" + amount, Mint);
        }
        void OpenChest()
        {
            if (!p.Open(out coins, out drop)) return;
            visuals.Clear();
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
            fx.Music("prize", false); fx.Sfx("ping");
            visuals.Reward(island.chest.TransformPoint(Vector3.up * .44f), .55f);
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
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
            SampleFrames();
#endif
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
            if (page == Page.Campaign) OperationsStep();
            if (page == Page.Crew) CrewStep();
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
            bool finishing = duel.VictorySequence;
            float finishDelta = Time.captureDeltaTime > 0 ? Time.captureDeltaTime : Time.unscaledDeltaTime;
            duel.Tick(finishing ? finishDelta : dt, move);
            island.Tick(); PoseActors(dt);
            if (duel.phase == Phase.Flight) return;
            if (!finishing) CameraStep(dt);
            HudStep(dt);
            float speed = Mathf.Abs(duel.player.speed);
            if (speed < .1f) steps = 0;
            else if ((steps -= dt * speed / Footwork.CycleLength(speed)) <= 0)
            {
                steps += .5f;
                fx.Sfx("step", .36f);
            }
            if (duel.phase == Phase.Finish && duel.left <= 0)
            {
                if (duel.Won)
                {
                    FinishCamera();
                    int previous = CayBook.Arena(p.stage - 1);
                    p.Victory(mission, book);
                    if (CayBook.Arena(p.stage - 1) > previous) unlockedOperation = previous + 1;
                    fx.Music("win", false);
                }
                Go(Page.Results);
            }
        }
        void LateUpdate()
        {
            preview?.Tick();
            if (page == Page.Match && duel.phase == Phase.Flight) FollowShot(1 - duel.left / Duel.FlightSeconds);
            if (page == Page.Match && duel.phase == Phase.Finish && duel.Won) FinishCamera();
            if (page == Page.Results && victoryFade) victoryFade.alpha = Mathf.SmoothStep(0, 1, age * 4);
        }
        void PoseActors(float dt)
        {
            if (duel.phase == Phase.Flight) return;
            bool finish = duel.phase == Phase.Finish;
            if (reloadDelay > 0 && (reloadDelay -= dt) <= 0 && duel.gun.reload > 0 && !finish)
            {
                fx.Sfx("reload"); island.scout.Pose("Reloading", .08f, duel.gun.reload);
            }
            island.scout.Sight(duel.phase == Phase.Attack && duel.gun.reload <= 0 ? new Vector3(aim.x, aim.y + kick, Duel.Distance) : null);
            bool aiming = duel.phase == Phase.Defense || (duel.phase == Phase.Hide && duel.left <= .25f);
            island.rival.Sight(aiming ? new Vector3(duel.mark.x, duel.mark.y, 0) : null);
            bool celebrate = finish && (!duel.Won || Duel.VictorySeconds - duel.left >= Duel.CheerAt);
            island.scout.Update(duel.player, false, celebrate, duel.phase == Phase.Attack, dt);
            island.rival.Update(duel.enemy, true, finish, aiming, dt);
            if (finish && duel.Won) island.rival.anim.speed = 1.22f;
        }
        void CameraStep(float dt)
        {
            if (duel.phase == Phase.Flight) return;
            if (duel.phase == Phase.Finish && duel.Won) { FinishCamera(); return; }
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
