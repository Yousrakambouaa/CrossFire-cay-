using System;
using System.Collections.Generic;
using UnityEngine;
namespace Cay
{
    public enum Phase { Intro, Attack, Hide, Defense, Finish, Flight }
    public enum Hit { Miss, Graze, Body, Critical, Head, Cover, Blast }
    public enum Prop { Wall, Crate, Barrel, Fence, Steel, Bags, Hay }
    public class Barrier
    {
        public Prop kind;
        public bool home, flank;
        public float x, width, height, bottom, fallSpeed;
        // Leave room for bent knees behind the deeper stacks.
        public float Z => home ? (flank ? 1.19f : .88f) : Duel.Distance - (flank ? 1.19f : .66f);
        public bool Wood => kind is Prop.Crate or Prop.Fence;
        public bool Metal => kind == Prop.Steel;
        internal MeshCollider skin;
        public bool Soft => kind is Prop.Bags or Prop.Hay;
        public float Depth => kind == Prop.Fence ? .22f : kind == Prop.Steel ? .42f : kind == Prop.Wall ? width * .3824f : kind == Prop.Barrel ? .78f : flank ? width * .6778f : .6778f;
        public Bounds Volume => new Bounds(new Vector3(x, bottom + height * .5f, Z), new Vector3(width, height, Depth));
        public float Top => bottom + height;
        public Vector3 Normal(Vector3 contact)
        {
            var box = Volume;
            var d = contact - box.center;
            var e = box.extents;
            float x = Mathf.Abs(d.x) / e.x, y = Mathf.Abs(d.y) / e.y, z = Mathf.Abs(d.z) / e.z;
            if (x > y && x > z) return Vector3.right * Mathf.Sign(d.x);
            return y > z ? Vector3.up * Mathf.Sign(d.y) : Vector3.forward * Mathf.Sign(d.z);
        }
        public int hp, max;
        public bool Contains(Vector2 p) => hp > 0 && Mathf.Abs(x - p.x) <= width * .5f && p.y >= bottom && p.y < Top;
        public Barrier(Prop type, bool near, float pos, float w, float h, int life)
        {
            kind = type; home = near; x = pos; width = w; height = h; hp = max = life;
        }
    }
    public class Fighter
    {
        public float x, speed;
        public bool crouch;
        public int health, max;
        public float bodyGuard, headGuard;
        public float Head => crouch ? 1.08f : 1.64f;
        readonly CombatRules rules;
        public int absorbed;
        public Fighter(int hp, CombatRules rules = null) { health = max = hp; this.rules = rules ?? new CombatRules(); }
        public Hit Zone(Vector2 aim)
        {
            float dx = Mathf.Abs(aim.x - x), y = aim.y;
            if (y < 0 || y > Head + .18f || dx > .35f) return Hit.Miss;
            if (y >= Head - .16f) return dx <= .16f ? Hit.Head : dx <= .225f ? Hit.Graze : Hit.Miss;
            if (dx > .26f || y < Head * .45f) return Hit.Graze;
            return dx < .115f && y > Head * .68f ? Hit.Critical : Hit.Body;
        }
        public int Damage(int power, Hit zone, out int absorbed)
        {
            float raw = power * rules.Factor(zone);
            float guard = zone == Hit.Head ? headGuard : bodyGuard;
            int reduced = Mathf.RoundToInt(raw * (1 - Mathf.Clamp01(guard)));
            absorbed = Mathf.RoundToInt(raw) - reduced;
            return Mathf.Min(health, reduced);
        }
        public int Hurt(int power, Hit zone)
        {
            int damage = Damage(power, zone, out absorbed);
            health -= damage; return damage;
        }
    }
    public class Magazine
    {
        public Item spec;
        public int ammo;
        public float cool, reload;
        public Magazine(Item gun) { spec = gun; ammo = gun.mag; }
        public void Tick(float dt)
        {
            cool = Mathf.Max(0, cool - dt);
            if (reload > 0 && (reload = Mathf.Max(0, reload - dt)) == 0) ammo = spec.mag;
        }
        public bool Fire()
        {
            if (cool > .00001f || reload > 0 || ammo <= 0) return false;
            cool = 1 / spec.rate; if (--ammo == 0) reload = spec.reload; return true;
        }
    }
    public class Duel
    {
        public const float Distance = 21;
        public const float FlightSeconds = 1.5f, CheerAt = 3.3f, VictorySeconds = CheerAt + 2.1f;
        public bool VictorySequence => phase == Phase.Flight || phase == Phase.Finish && Won;
        public Vector3 FlightTarget => pending.point;
        public Hit FlightHit => pending.hit;
        (Hit hit, Barrier block, Vector3 point, int power) pending;
        public const float FinishSeconds = 2.25f;
        public const float DodgeSpeed = 5.2f;
        public readonly Fighter player, enemy;
        public readonly List<Barrier> props = new();
        public readonly List<float> pickups = new();
        public readonly Contract level;
        public readonly Magazine gun;
        public Phase phase { get; private set; }
        public bool Won => enemy.health <= 0;
        public int shots, round, claimed;
        public float left, shotIn;
        public Vector2 mark;
        public const float Lane = 4.72f;
        public bool Locked => phase == Phase.Defense && shotIn <= commitment;
        public float ImpactScale { get; private set; } = 1;
        public Vector2 ShotPoint { get; private set; }
        public readonly int enemyRifle;
        public readonly Magazine enemyGun;
        readonly float skill;
        float reaction, commitment, sampleIn, lastSeen;
        Vector2 observed, drift, aimVelocity;
        public Vector3 Origin(bool home) => new Vector3((home ? enemy.x : player.x) + (home ? -.12f : .12f), 1.44f, home ? Distance : 0);
        public Barrier Trace(bool home, Vector2 at, out Vector2 contact)
        {
            var block = TraceRay(home, at, out var point);
            contact = point;
            return block;
        }
        public Barrier TraceRay(bool home, Vector2 at, out Vector3 contact)
        {
            Vector3 start = Origin(home), end = new Vector3(at.x, at.y, home ? 0 : Distance);
            var ray = new Ray(start, end - start);
            float nearest = Distance * 2;
            Barrier first = null; contact = end;
            foreach (var b in props)
            {
                if (b.home != home || b.hp <= 0 || !b.Volume.IntersectRay(ray, out float t) || t >= nearest) continue;
                if (b.skin)
                {
                    if (!b.skin.Raycast(ray, out var surface, nearest)) continue;
                    t = surface.distance;
                }
                nearest = t; first = b; contact = ray.GetPoint(t);
            }
            return first;
        }
        public Action<Phase> changed;
        public Action<bool, Vector3, Hit, int, Barrier> impact;
        public Action<int, float> pickup;
        public Action<bool> fire;
        public Action<Barrier, Vector3> splashImpact;
        readonly System.Random random;
        readonly CayBook book;
        readonly int power;
        float plan, destination, duck;
        float Roll() => (float)random.NextDouble();
        public Duel(CayBook data, Profile p, int mission, int seed)
        {
            book = data; level = data.missions[mission]; random = new System.Random(seed);
            player = new Fighter(data.hp[p.actor] + (p.vest ? data.combat.vestHealth * p.bags[4].Rank : 0), data.combat);
            player.bodyGuard = p.vest ? p.Guard(data, 4) : 0; player.headGuard = p.helmet ? p.Guard(data, 3) : 0;
            enemy = new Fighter(level.health, data.combat);
            enemyRifle = level.rival - 1;
            enemyGun = new Magazine(data.items[enemyRifle]);
            skill = Mathf.InverseLerp(.32f, .14f, level.error);
            gun = new Magazine(data.items[p.rifle]); power = p.Power(data, p.rifle);
            for (int i = 0; i < 2; i++)
            {
                bool home = i == 0;
                int sign = (home ? -1 : 1) * (level.layout == 1 ? -1 : 1);
                void Add(Prop type, float x, float w, float h, int hp) => props.Add(new Barrier(type, home, x * sign, w, h, hp));
                if (CayBook.Arena(mission) == 4)
                {
                    // Chest-high steel leaves a standing firing lane. The second
                    // berth trades this refuge for an exposed crossing and a stepped stack.
                    if (mission % 2 == 0)
                    {
                        Add(Prop.Steel, 0, 1.46f, 1.18f, data.concrete * 2);
                        Add(Prop.Crate, -1.68f, 1.13f, 1.18f, data.wood + 22);
                        Add(Prop.Barrel, -2.87f, .78f, 1.15f, 1);
                        Wall(home, 2.19f * sign, .65f, 5);
                        Add(Prop.Steel, -4.22f, 1.56f, 1.21f, data.concrete * 2);
                        Add(Prop.Crate, 4.24f, 1.27f, 1.26f, data.wood + 22);
                    }
                    else
                    {
                        Add(Prop.Crate, 1.24f, 1.24f, 1.18f, data.wood + 22);
                        Add(Prop.Barrel, 2.5f, .78f, 1.15f, 1);
                        Add(Prop.Steel, -1.52f, 1.88f, 1.19f, data.concrete * 2);
                        props.Add(new Barrier(Prop.Crate, home, -1.91f * sign, .72f, .65f, data.wood) { bottom = 1.19f });
                        Wall(home, -3.83f * sign, .65f, 5);
                        Add(Prop.Steel, 4, 1.8f, 1.29f, data.concrete + 24);
                    }
                    continue;
                }
                if (mission >= 6)
                {
                    int arena = CayBook.Arena(mission);
                    bool alternate = mission % 2 != 0;
                    if (alternate) sign *= -1;
                    // Mirror the two lanes. Leave the central firing line open.
                    float wall = arena == 1 ? 1.46f : arena == 2 ? 2.54f : 1.68f;
                    Wall(home, -wall * sign, alternate ? .56f : .65f, alternate ? 7 : 5);
                    Add(Prop.Barrel, arena == 2 ? -.94f : -3.14f, .78f, 1.15f, 1);
                    Prop front = arena == 3 ? Prop.Steel : arena == 1 && !alternate ? Prop.Bags : Prop.Fence;
                    Add(front, alternate ? 2.63f : 1.43f, 1.86f, alternate ? 1.24f : 1.1f,
                        front == Prop.Steel ? data.concrete + 24 : data.wood);
                    Add(arena == 2 ? Prop.Hay : Prop.Crate, alternate ? .97f : 3.12f, 1.22f, alternate ? .89f : 1.13f, data.wood);
                }
                else
                {
                Wall(home, -1.425f * sign, level.layout == 2 ? .56f : .67f, level.layout == 2 ? 7 : 5);
                Add(Prop.Crate, 1.28f, 1.33f, 1.02f, data.wood);
                Add(Prop.Barrel, -2.84f, .78f, 1.15f, 1);
                if (level.layout == 1) Add(Prop.Crate, 2.75f, 1.38f, 1.4f, data.wood);
                if (level.layout == 2) Wall(home, 2.75f * sign, .51f, 7);
                if (level.layout == 2) Add(Prop.Crate, 0, 1.13f, .74f, data.wood);
                }
                // The scenery stacks occupy the same firing plane as the other cover.
                foreach (int side in new[] { -1, 1 })
                {
                    props.Add(new Barrier(Prop.Crate, home, side * 4.66f, 1.64f, 1.015f, data.wood) { flank = true });
                    props.Add(new Barrier(Prop.Crate, home, side * 4.56f, .95f, .618f, data.wood) { bottom = 1.015f, flank = true });
                }
            }
            pickups.AddRange(new[] { -2.45f, -.95f, 1.32f, 2.82f });
            Switch(Phase.Intro);
        }
        void Wall(bool home, float center, float size, int courses)
        {
            float rise = size * .369f;
            for (int row = 0; row < courses; row++)
            {
                int count = 3 - row % 2;
                for (int col = 0; col < count; col++)
                    props.Add(new Barrier(Prop.Wall, home, center + (col - (count - 1) * .5f) * size, size, rise, book.concrete) { bottom = row * rise });
            }
        }
        bool settling;
        // Resolve bottom-up. A half-block overlap supports a staggered course.
        void Settle(float dt)
        {
            settling = false;
            foreach (var b in props)
            {
                if (b.hp <= 0 || b.bottom <= 0) continue;
                float floor = 0;
                foreach (var s in props)
                    if (s.home == b.home && (s.kind == b.kind || (s.kind == Prop.Steel && b.kind == Prop.Crate)) && s.hp > 0 && s.bottom < b.bottom - .001f
                        && Mathf.Abs(s.x - b.x) < (s.width + b.width) * .49f)
                        floor = Mathf.Max(floor, s.Top);
                if (b.bottom <= floor + .0001f) { b.fallSpeed = 0; continue; }
                b.fallSpeed += 14 * dt;
                b.bottom = Mathf.Max(floor, b.bottom - b.fallSpeed * dt);
                if (b.bottom > floor) settling = true;
                else b.fallSpeed = 0;
            }
        }
        float firingX;
        // Step out from tall cover when the turn changes. Low cover can be fired over.
        float FindOpening(Fighter shooter, bool home)
        {
            for (int i = 0; i < 100; i++)
            {
                float x = shooter.x + (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * .1f;
                if (Mathf.Abs(x) > Lane) continue;
                bool clear = true;
                foreach (var b in props)
                    if (b.home == home && b.hp > 0 && b.Top > 1.32f && Mathf.Abs(x - b.x) < b.width * .5f + .39f) { clear = false; break; }
                if (clear) return x;
            }
            return shooter.x;
        }
        void Peek(Fighter f, float dt)
        {
            float previous = f.x;
            f.x = Mathf.MoveTowards(f.x, firingX, DodgeSpeed * dt);
            f.speed = (f.x - previous) / dt;
        }
        void Switch(Phase next)
        {
            phase = next; left = next switch { Phase.Intro => 2.1f, Phase.Hide => 2.2f, Phase.Finish => Won ? VictorySeconds : FinishSeconds, _ => level.duration };
            enemy.speed = 0; enemy.crouch = false;
            if (next != Phase.Defense) player.speed = 0;
            player.crouch = next == Phase.Hide || next == Phase.Defense;
            if (next == Phase.Hide) firingX = FindOpening(enemy, false);
            if (next == Phase.Attack) firingX = FindOpening(player, true);
            if (next == Phase.Attack) { plan = round == 0 ? 1.25f : .48f; destination = enemy.x; duck = 0; }
            if (next == Phase.Defense) { round++; SetTarget(); }
            changed?.Invoke(next);
        }
        void SetTarget()
        {
            var rules = book.combat;
            commitment = Mathf.Lerp(rules.easyCommit, rules.hardCommit, skill);
            reaction = Mathf.Lerp(rules.slowReaction, rules.fastReaction, skill) * (.85f + .35f * Roll());
            shotIn = Mathf.Max(level.interval * (.94f + .12f * Roll()), Mathf.Max(enemyGun.cool, enemyGun.reload));
            // A long tail gives occasional wide estimates. Resolve never rerolls a committed shot.
            float error = Roll() * 2 - 1;
            float spread = level.error + rules.wideError * Mathf.Pow(Mathf.Abs(error), Mathf.Lerp(6, 14, skill));
            drift = new Vector2(error * spread, (Roll() - .5f) * level.error);
            observed = new Vector2(mark.x, Roll() < .2f ? 1.08f : .74f);
            sampleIn = 0; aimVelocity = Vector2.zero;
        }
        void Track(float dt)
        {
            float step = Mathf.Min(dt, shotIn - commitment);
            if (step <= 0) return;
            if (reaction > 0) { reaction -= step; return; }
            if ((sampleIn -= step) <= 0)
            {
                sampleIn = Mathf.Lerp(.18f, .075f, skill);
                var point = new Vector2(player.x, observed.y);
                // Lose sight in cover. Suppress the last position or pick the visible obstacle.
                if (Trace(true, point, out _) == null) lastSeen = observed.x = point.x;
                else if (Roll() < .21f) observed.x = point.x;
                else sampleIn += .17f;
            }
            var rules = book.combat;
            float limit = Mathf.Lerp(rules.slowTrack, rules.fastTrack, skill);
            var next = Vector2.SmoothDamp(mark, observed + drift, ref aimVelocity, Mathf.Lerp(.21f, .105f, skill), limit, step);
            mark = Vector2.MoveTowards(mark, next, limit * step);
        }
        public void Tick(float dt, float move)
        {
            if (dt <= 0) return;
            left = Mathf.Max(0, left - dt);
            // Hold the registered target and cover in place until the round arrives.
            if (phase == Phase.Flight)
            {
                if (left <= 0) Apply(false, pending, power);
                return;
            }
            if (settling) Settle(dt);
            if (phase == Phase.Finish) return;
            gun.Tick(dt); enemyGun.Tick(dt);
            if (phase == Phase.Attack) { Peek(player, dt); Evade(dt); }
            if (phase == Phase.Hide)
            {
                Peek(enemy, dt);
                if (left > .25f && Trace(true, new Vector2(player.x, player.Head), out _) == null) lastSeen = player.x;
                mark = new Vector2(Mathf.Lerp(enemy.x, lastSeen, .65f), 1.14f);
            }
            if (phase == Phase.Hide || phase == Phase.Defense)
            {
                float prev = player.x;
                // Integrate the short acceleration ramp even on a long frame.
                float target = Mathf.Clamp(move, -1, 1) * DodgeSpeed;
                float remaining = dt, velocity = player.speed, travel = 0;
                if (velocity * target < 0)
                {
                    // Brake through zero before accelerating in the new direction.
                    float brake = Mathf.Min(remaining, Mathf.Abs(velocity) / 136);
                    velocity = Mathf.MoveTowards(velocity, 0, 136 * brake);
                    travel = (player.speed + velocity) * .5f * brake;
                    remaining -= brake;
                }
                float accel = target == 0 ? 104 : 88;
                float ramp = Mathf.Min(remaining, Mathf.Abs(target - velocity) / accel);
                float nextSpeed = Mathf.MoveTowards(velocity, target, accel * remaining);
                travel += (velocity + nextSpeed) * .5f * ramp + target * (remaining - ramp);
                player.x = Mathf.Clamp(prev + travel, -Lane, Lane);
                player.speed = Mathf.Abs(player.x) >= Lane ? 0 : nextSpeed;
                for (int i = pickups.Count - 1; i >= 0; i--) if (Mathf.Abs(player.x - pickups[i]) < .39f)
                    {
                        float x = pickups[i]; pickups.RemoveAt(i); claimed += 20; pickup?.Invoke(20, x);
                    }
                if (phase == Phase.Defense)
                {
                    Track(dt);
                    shotIn -= dt;
                    if (shotIn <= 0 && enemyGun.Fire())
                    {
                        ShotPoint = mark;
                        fire?.Invoke(false);
                        Resolve(true, mark, Mathf.RoundToInt(Mathf.Lerp(level.damage, enemyGun.spec.power, book.combat.enemyWeaponWeight)));
                        if (phase == Phase.Finish) return;
                        SetTarget();
                    }
                }
            }
            if (left <= 0) Switch(phase switch { Phase.Attack => Phase.Hide, Phase.Hide => Phase.Defense, _ => Phase.Attack });
        }
        void Evade(float dt)
        {
            plan -= dt; duck -= dt;
            if (plan <= 0)
            {
                Barrier best = null; float score = 0;
                foreach (var b in props)
                {
                    if (b.home || b.bottom > 0 || b.hp <= 0 || b.kind == Prop.Barrel || Mathf.Abs(b.x - enemy.x) < .48f) continue;
                    float top = b.Top;
                    if (b.flank) foreach (var upper in props) if (!upper.home && upper.flank && upper.hp > 0 && Mathf.Abs(upper.x - b.x) < .2f) top = Mathf.Max(top, upper.Top);
                    float v = Roll() * 1.28f + Mathf.Min(1.45f, top) * b.hp / b.max - .075f * Mathf.Abs(b.x - enemy.x);
                    if (v > score) { score = v; best = b; }
                }
                destination = best != null && Roll() < .77f ? best.x : (Roll() * 2 - 1) * Lane;
                plan = Mathf.Abs(destination - enemy.x) / level.speed + .52f + Roll() * .8f;
                duck = 0;
            }
            float prev = enemy.x; enemy.x = Mathf.MoveTowards(prev, destination, level.speed * dt);
            enemy.speed = (enemy.x - prev) / dt;
            if (prev != enemy.x && destination == enemy.x) duck = level.rival == 2 ? 1.05f : .64f;
            enemy.crouch = duck > 0 && props.Exists(b => !b.home && b.hp > 0 && b.kind != Prop.Barrel && Mathf.Abs(b.x - enemy.x) < .45f);
        }
        public bool Shoot(Vector2 aim)
        {
            if (phase != Phase.Attack || left <= 0 || !gun.Fire()) return false;
            ShotPoint = aim; shots++;
            var shot = Prepare(false, aim, power);
            bool lethal = enemy.Damage(shot.power, shot.hit, out _) == enemy.health;
            if (lethal)
            {
                pending = shot;
                phase = Phase.Flight;
                left = FlightSeconds;
                changed?.Invoke(phase);
            }
            fire?.Invoke(true);
            if (!lethal) Apply(false, shot, power);
            return true;
        }
        public static int Splash(int strength, float distance, float radius) => radius <= 0 ? 0 : Mathf.RoundToInt(strength * Mathf.Clamp01(1 - distance / radius));
        void Resolve(bool home, Vector2 aim, int strength) => Apply(home, Prepare(home, aim, strength), strength);

        (Hit hit, Barrier block, Vector3 point, int power) Prepare(bool home, Vector2 aim, int strength)
        {
            Fighter victim = home ? player : enemy;
            Hit hit = victim.Zone(aim);
            Barrier block = TraceRay(home, aim, out var point);
            if (block != null) hit = block.kind == Prop.Barrel ? Hit.Blast : Hit.Cover;
            if (hit == Hit.Blast)
            {
                Vector3 centerBlast = block.Volume.center;
                var target = new Vector3(victim.x, centerBlast.y, home ? 0 : Distance);
                float distance = Vector3.Distance(centerBlast, target);
                strength = Splash(book.blastDamage, distance, book.blastRadius);
                var wave = new Ray(centerBlast, target - centerBlast);
                foreach (var shield in props)
                    if (shield != block && shield.home == home && shield.hp > 0 && shield.Volume.IntersectRay(wave, out float t) && t < distance)
                    {
                        strength = Mathf.RoundToInt(strength * book.combat.blastShield); break;
                    }
            }
            return (hit, block, point, strength);
        }

        void Apply(bool home, (Hit hit, Barrier block, Vector3 point, int power) shot, int strength)
        {
            ImpactScale = Mathf.Clamp(Mathf.Sqrt((float)strength / Mathf.Max(1, book.items[0].power)), .78f, 1.4f);
            Fighter victim = home ? player : enemy;
            var (hit, block, point, damagePower) = shot;
            if (block != null)
            {
                // Even a max-rank rifle must fracture fresh cover before removing it.
                int minimum = block.kind != Prop.Barrel && block.hp == block.max ? 1 : 0;
                block.hp = Mathf.Max(minimum, block.hp - strength);
                if (block.hp == 0) settling = true;
                if (block.kind == Prop.Barrel)
                {
                    Vector3 centerBlast = block.Volume.center;
                    foreach (var b in props) if (b.home == home && b.hp > 0)
                        {
                            int splash = Splash(book.blastDamage, Vector3.Distance(b.Volume.center, centerBlast), book.blastRadius);
                            if (splash > 0)
                            {
                                b.hp = Mathf.Max(0, b.hp - splash);
                                var outward = new Ray(centerBlast, b.Volume.center - centerBlast);
                                b.Volume.IntersectRay(outward, out float entry);
                                splashImpact?.Invoke(b, outward.GetPoint(entry));
                            }
                        }
                }
            }
            int dealt = victim.Hurt(damagePower, hit);
            impact?.Invoke(home, point, hit, dealt, block);
            if (victim.health == 0) Switch(Phase.Finish);
        }
    }
}
