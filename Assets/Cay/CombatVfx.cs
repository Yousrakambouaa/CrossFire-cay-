using UnityEngine;
using UnityEngine.Rendering;

namespace Cay
{
    // Run after the animated hand solve, including on the first rendered frame of recoil.
    [DefaultExecutionOrder(200)]
    public sealed class CombatVfx : MonoBehaviour
    {
        // Same order as the production Field Guide. Only the stripped URP prefabs are instantiated.
        enum Kind { Flash, Hit, Ground, Smoke, Explosion, Spark, Metal, Concrete, Wood, Steel, Sand }
        sealed class Burst
        {
            public GameObject root;
            public ParticleSystem[] systems;
            public int[] limits;
            public float until;
            public Performer follow;
        }

        readonly Burst[][] pool = new Burst[11][];
        static readonly string[] surfaces = { "Concrete NoCollision", "Wood NoCollision", "Metal", "Sand" };
        Profile profile;
        Camera cam;
        Sprite boom, crack, critical, flare, fire, star, strike, dust;
        SpriteRenderer lettering, flame, jet, glint, hit, plume;
        Transform hitBone;
        Vector3 hitOffset, sandOrigin;
        float sandStart, sandSize;
        float hitStart, hitSize;
        Vector3 hitOrigin;
        float nextWord, wordStart, wordSize, wordSide, fireStart, jetStart, jetDuration, jetSize, glintStart;
        Vector3 wordOrigin, fireOrigin, glintOrigin;
        Performer shooter;
        public bool ShowingWord => lettering.enabled;
        public bool Detailed(Vector3 at) => profile.high && (cam.transform.position - at).sqrMagnitude < 16 * 16;

        public void Initialize(CayBook book, Profile settings, Camera camera)
        {
            profile = settings;
            cam = camera;
            for (int i = 0; i < pool.Length; i++)
            {
                var kind = (Kind)i;
                int count = kind == Kind.Smoke ? 5 : kind == Kind.Spark ? 2 : 1;
                var row = pool[i] = new Burst[count];
                for (int j = 0; j < count; j++)
                {
                    // Reuse Explosion 1's hot, gravity-driven streaks without the fireball or ring.
                    var source = i >= (int)Kind.Concrete
                        ? Resources.Load<GameObject>("Impacts/WFX_BImpact " + surfaces[i-(int)Kind.Concrete])
                        : kind == Kind.Metal ? book.particles[(int)Kind.Explosion].transform.Find("Sparks").gameObject : book.particles[i];
                    var root = Instantiate(source, transform);
                    root.SetActive(false);
                    var systems = root.GetComponentsInChildren<ParticleSystem>(true);
                    var b = row[j] = new Burst { root = root, systems = systems, limits = new int[systems.Length] };
                    for (int k = 0; k < systems.Length; k++)
                    {
                        var ps = systems[k];
                        var main = ps.main;
                        main.playOnAwake = false;
                        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                        main.stopAction = ParticleSystemStopAction.None;
                        main.loop = false;
                        var lights = ps.lights;
                        lights.enabled = false;
                        var r = ps.GetComponent<ParticleSystemRenderer>();
                        r.shadowCastingMode = ShadowCastingMode.Off;
                        r.receiveShadows = false;
                        b.limits[k] = Mathf.Min(main.maxParticles, kind == Kind.Explosion && ps.name == "Smoke" ? 7 : 14);
                        if (kind == Kind.Flash || kind == Kind.Hit) main.simulationSpace = ParticleSystemSimulationSpace.Local;
                        if (kind == Kind.Metal || (kind == Kind.Steel && ps.name == "Sparks"))
                        {
                            var cone = ps.shape;
                            cone.enabled = true;
                            cone.shapeType = ParticleSystemShapeType.Cone;
                            cone.angle = 66;
                            cone.radius = .01f;
                            main.startSpeed = new ParticleSystem.MinMaxCurve(4, 11);
                            main.startLifetime = new ParticleSystem.MinMaxCurve(.09f, .24f);
                            main.startSize = .045f;
                            if (kind == Kind.Steel)
                            {
                                main.startLifetime = new ParticleSystem.MinMaxCurve(.16f,.29f);
                                main.startSize = .082f;
                                main.startColor = new Color(1,.79f,.32f,1);
                                var emission = ps.emission;
                                emission.enabled = true;
                                emission.SetBursts(new[] { new ParticleSystem.Burst(0, (short)10) });
                            }
                            r.velocityScale = .045f;
                        }
                        if (kind != Kind.Smoke) continue;
                        // Keep the soft puffs, drop the radial hit ring. Aim local +Z out of the surface.
                        if (ps.gameObject != root) { ps.gameObject.SetActive(false); continue; }
                        var shape = ps.shape;
                        shape.shapeType = ParticleSystemShapeType.Cone;
                        shape.radius = .08f;
                        shape.angle = 55;
                        main.startSpeed = new ParticleSystem.MinMaxCurve(2, 6);
                        main.startLifetime = new ParticleSystem.MinMaxCurve(.22f, .44f);
                        main.startSize = new ParticleSystem.MinMaxCurve(.55f, 1.1f);
                    }
                }
            }
            Sprite Art(string id, float pivot = .5f)
            {
                var t = book.Pic(id);
                return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(pivot, .5f),
                    t.width, 0, SpriteMeshType.FullRect);
            }
            boom = Art("Word1"); crack = Art("Word2"); critical = Art("Word3");
            flare = Art("Burst2", .035f); fire = Art("Burst1"); star = Art("Burst7");
            strike = Art("Burst0");
            dust = Art("Burst3");
            SpriteRenderer Layer(string label, Sprite sprite, int order)
            {
                var obj = new GameObject(label);
                obj.transform.SetParent(transform, false);
                var r = obj.AddComponent<SpriteRenderer>();
                r.sprite = sprite;
                r.sortingOrder = order;
                r.enabled = false;
                return r;
            }
            lettering = Layer("Action lettering", boom, 4);
            flame = Layer("Ignition", fire, 1);
            jet = Layer("Muzzle jet", flare, 2);
            glint = Layer("Reward glint", star, 2);
            hit = Layer("Contact", strike, 2);
            plume = Layer("Sand spray", dust, 1);
        }

        void OnDestroy()
        {
            Destroy(boom); Destroy(crack); Destroy(critical);
            Destroy(flare); Destroy(fire); Destroy(star);
            Destroy(strike); Destroy(dust);
        }

        public void Clear()
        {
            foreach (var row in pool)
                foreach (var b in row)
                {
                    b.root.SetActive(false);
                    b.until = 0;
                    b.follow = null;
                }
            lettering.enabled = flame.enabled = jet.enabled = glint.enabled = hit.enabled = plume.enabled = false;
            hitBone = null;
            nextWord = 0;
            shooter = null;
        }

        void Play(Kind kind, Vector3 at, Quaternion rotation, float scale, float duration, float speed,
            Color? tint = null, Performer follow = null, bool secondary = false)
        {
            var row = pool[(int)kind];
            bool detailed = Detailed(at);
            int capacity = profile.high ? row.Length : Mathf.Min(2, row.Length);
            var b = row[0];
            for (int i = 1; i < capacity; i++) if (row[i].until < b.until) b = row[i];
            if (secondary && b.until > Time.time) return;
            b.root.SetActive(false);
            var t = b.root.transform;
            t.SetPositionAndRotation(at, rotation);
            t.localScale = Vector3.one * scale;
            b.follow = follow;
            b.until = Time.time + duration;
            b.root.SetActive(true);
            for (int i = 0; i < b.systems.Length; i++)
            {
                var ps = b.systems[i];
                if (!ps.gameObject.activeSelf) continue;
                ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main;
                main.simulationSpeed = speed;
                main.maxParticles = Mathf.Min(b.limits[i], kind == Kind.Smoke ? (detailed ? 7 : 3) : detailed ? 14 : 6);
                if (tint.HasValue) main.startColor = tint.Value;
                // Start the burst now, even on the first slow-motion frame.
                ps.Simulate(.012f / speed, false, true, false);
                ps.Play(false);
            }
        }

        public void Fire(Performer actor, float power, bool cinematic)
        {
            shooter = actor;
            var at = actor.Muzzle;
            var rotation = Quaternion.LookRotation(-actor.rifle.right);
            jetStart = Time.time;
            jetDuration = cinematic ? .023f : .088f;
            jetSize = (cinematic ? .19f : .36f) * power;
            jet.enabled = true;
            Play(Kind.Flash, at, rotation, jetSize * .24f, jetDuration, .88f / jetDuration, null, actor);
            Play(Kind.Smoke, at, rotation, jetSize * .36f, cinematic ? .08f : .34f,
                cinematic ? 6 : 1.4f, new Color(.84f, .8f, .73f, .55f));
        }

        void Word(Sprite sprite, Vector3 at, float size)
        {
            if (Time.time < nextWord && sprite != boom) return;
            nextWord = Time.time + 1.15f;
            wordSide = cam.WorldToViewportPoint(at).x > .5f ? -1 : 1;
            wordStart = Time.time;
            wordOrigin = at;
            wordSize = size;
            lettering.sprite = sprite;
            lettering.enabled = true;
        }

        public void Cover(Barrier block, Vector3 point, float power, bool secondary)
        {
            var normal = block.Normal(point);
            var facing = Quaternion.LookRotation(normal, Mathf.Abs(normal.y)>.98f ? Vector3.forward : Vector3.up);
            if (block.kind == Prop.Barrel)
            {
                var center = block.Volume.center;
                Play(Kind.Metal, point, Quaternion.LookRotation(normal), .37f, .23f, 1.1f);
                Play(Kind.Explosion, center, Quaternion.Euler(90, 0, 0), .29f, 1.05f, 1.55f);
                fireOrigin = center;
                fireStart = Time.time;
                flame.enabled = true;
                Word(boom, center, 1.26f);
                return;
            }
            bool broken = block.hp == 0;
            if (block.Metal)
            {
                Play(Kind.Steel, point, facing, .56f * power, .29f, 1.08f);
                if (broken && !secondary) Word(crack, point, .84f);
                return;
            }
            bool wood = block.Wood;
            if (secondary && !Detailed(point)) return;
            if(block.Soft)
            {
                bool bags=block.kind==Prop.Bags;
                Color softDust=bags ? new Color(.92f,.74f,.49f,.72f) : new Color(.97f,.76f,.42f,.38f);
                if(bags && !secondary)
                    Play(Kind.Sand,point,facing,.32f*power,.45f,1.38f,softDust);
                Play(Kind.Smoke,point,facing,(broken ? .27f : bags ? .14f : .105f)*power,.38f,1.18f,softDust,secondary:secondary);
                return;
            }
            var dust = wood ? new Color(.91f, .54f, .25f, .75f) : new Color(.78f, .76f, .72f, .78f);
            if(secondary) Play(Kind.Smoke,point,facing,.18f*power,.38f,1.2f,dust,secondary:true);
            else Play(wood ? Kind.Wood : Kind.Concrete,point,facing,(broken?.71f:.48f)*power,.48f,1.55f,dust);
            if (broken && !secondary) Word(crack, point, .88f);
        }

        public void SettleFill(Vector3 at, bool hay)
        {
            var dust=hay ? new Color(.93f,.71f,.36f,.34f) : new Color(.88f,.68f,.45f,.53f);
            Play(Kind.Smoke,at,Quaternion.Euler(-90,0,0),hay ? .14f : .19f,.39f,1.16f,dust,secondary:true);
        }

        public void Pavement(Vector3 point, float power) =>
            Play(Kind.Concrete, point, Quaternion.Euler(-90,0,0), .46f * power, .44f, 1.55f, new Color(.65f,.65f,.66f,.76f));

        public void Sand(Vector3 at, float power, bool field)
        {
            if(field)
            {
                Play(Kind.Sand,at,Quaternion.Euler(-90,0,0),.5f*power,.47f,1.45f,new Color(.63f,.41f,.21f,.8f));
                return;
            }
            sandOrigin = at;
            sandStart = Time.time;
            sandSize = .46f * power;
            plume.enabled = true;
            Play(Kind.Sand, at, Quaternion.Euler(-90, 0, 0), .55f * power, .45f, 1.55f, new Color(1, .77f, .4f));
            Play(Kind.Smoke, at, Quaternion.LookRotation(Vector3.up), .26f * power, .4f, 1.15f,
                new Color(.98f, .81f, .52f, .72f));
        }

        public void HitActor(Vector3 point, Vector3 normal, bool metal, bool strong, bool final, float power, Transform bone)
        {
            hitBone = bone;
            hitOffset = point - bone.position;
            hitOrigin = point;
            hitStart = Time.time;
            hitSize = (final ? .18f : metal ? .41f : .32f) * power;
            hit.enabled = true;
            if (metal) Play(Kind.Metal, point, Quaternion.LookRotation(normal), .36f * power, .24f, 1);
            Play(metal ? Kind.Spark : Kind.Hit, point, Quaternion.LookRotation(normal),
                (metal ? .19f : strong ? .17f : .12f) * power, .33f, 1.32f);
            if (strong && !metal && !final) Word(critical, point, .84f);
        }

        public void Reward(Vector3 at, float size)
        {
            Play(Kind.Spark, at, Quaternion.identity, size, .42f, 1);
            glintStart = Time.time;
            glintOrigin = at;
            glint.enabled = true;
        }

        void LateUpdate()
        {
            float now = Time.time;
            foreach (var row in pool)
                foreach (var b in row)
                {
                    if (!b.root.activeSelf) continue;
                    if (now >= b.until) { b.root.SetActive(false); b.follow = null; }
                    else if (b.follow != null && b.follow.rifle)
                        b.root.transform.SetPositionAndRotation(b.follow.Muzzle, Quaternion.LookRotation(-b.follow.rifle.right));
                }

            if (jet.enabled)
            {
                float t = (now - jetStart) / jetDuration;
                var axis = cam.transform.InverseTransformDirection(-shooter.rifle.right);
                float length = Mathf.Clamp01(new Vector2(axis.x, axis.y).magnitude * 1.6f);
                Draw(jet, shooter.Muzzle, t, jetSize * (1 - .6f * t), Mathf.Atan2(axis.y, axis.x) * Mathf.Rad2Deg,
                    length, .66f, length);
            }
            if (flame.enabled)
            {
                float t = (now - fireStart) / .34f;
                Draw(flame, fireOrigin + Vector3.up * (.52f * t), t, 1.15f * (.48f + Mathf.Sin(t * Mathf.PI) * .72f),
                    -9 + 21 * t, .88f, .8f + .5f * t, .9f);
            }
            if (lettering.enabled)
            {
                float t = Mathf.Clamp01((now - wordStart) / .48f);
                float depth = cam.WorldToViewportPoint(wordOrigin).z;
                float visible = 2 * depth * Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad * .5f) * Mathf.Min(1, cam.aspect);
                float size = Mathf.Min(wordSize, visible * .17f);
                float pop = Mathf.SmoothStep(.22f, 1.14f, t * 4) - .14f * Mathf.SmoothStep(0, 1, (t - .25f) * 4);
                var offset = new Vector3(wordSide * (.33f + .56f * t), .26f + .57f * Mathf.Sqrt(t), 0);
                Vector3 center = wordOrigin + cam.transform.rotation * offset * size;
                // Move along the view ray to clear the near face of falling cover without shifting the screen anchor.
                Draw(lettering, Vector3.MoveTowards(center, cam.transform.position, .69f), t, size * pop,
                    wordSide * Mathf.Lerp(-14, 7, Mathf.Sqrt(t)), 1, 1, depth > 0 ? 1 : 0);
            }
            if (plume.enabled)
            {
                float t = Mathf.Clamp01((now - sandStart) / .29f);
                float spread = Mathf.Sqrt(t);
                float size = sandSize * (.24f + .83f * spread);
                var lift = Vector3.up * (size * (.36f + t * .35f));
                Draw(plume, sandOrigin + lift + cam.transform.right * (.12f * t), t, size, 12 - 32 * t,
                    .58f + spread * .52f, 1.15f - .43f * t);
                plume.color = new Color(1, .79f, .44f, .86f * (1 - t * t));
            }
            if (hit.enabled)
            {
                // The first blended frame of Death can move a running target by a full head width.
                // Hold the impact core on the pose while loose sparks continue in world space.
                if (hitBone)
                {
                    hitOrigin = hitBone.position + hitOffset;
                    var core = pool[(int)Kind.Hit][0].root;
                    if (core.activeSelf) core.transform.position = hitOrigin;
                }
                float t = (now - hitStart) / .13f;
                float pop = Mathf.SmoothStep(.48f, 1, t * 3) * (1 - t * .48f);
                Draw(hit, Vector3.MoveTowards(hitOrigin, cam.transform.position, .31f), t, hitSize * pop,
                    -15 + 44 * t, 1, .83f + .24f * t);
            }
            if (glint.enabled)
            {
                float t = (now - glintStart) / .4f;
                Draw(glint, glintOrigin + Vector3.up * (.32f * t), t, .46f * Mathf.Sin(Mathf.PI * t), -23 + t * 51);
            }
        }

        void Draw(SpriteRenderer layer, Vector3 at, float t, float size, float angle, float x = 1, float y = 1, float opacity = 1)
        {
            if (t >= 1) { layer.enabled = false; return; }
            var tr = layer.transform;
            tr.SetPositionAndRotation(at, cam.transform.rotation * Quaternion.Euler(0, 0, angle));
            tr.localScale = new Vector3(x * size, y * size, 1);
            layer.color = new Color(1, 1, 1, opacity * (1 - Mathf.SmoothStep(0, 1, (t - .57f) / .43f)));
        }
    }
}
