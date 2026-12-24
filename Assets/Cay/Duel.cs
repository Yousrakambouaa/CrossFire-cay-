using System;
using System.Collections.Generic;
using UnityEngine;
namespace Cay
{
    public enum Phase { Intro, Attack, Hide, Defense, Finish }
    public enum Hit { Miss, Graze, Body, Critical, Head, Cover, Blast }
    public enum Prop { Wall, Crate, Barrel }
    public class Barrier
    {
        public Prop kind;
        public bool home, flank;
        public float x, width, height, bottom, fallSpeed;
        public float Top => bottom + height;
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
        public Fighter(int hp) { health = max = hp; }
        public Hit Zone(Vector2 aim)
        {
            float dx = Mathf.Abs(aim.x - x), y = aim.y;
            if (y < 0 || y > Head + .18f || dx > .35f) return Hit.Miss;
            if (y >= Head - .16f) return dx <= .16f ? Hit.Head : dx <= .225f ? Hit.Graze : Hit.Miss;
            if (dx > .26f || y < Head * .45f) return Hit.Graze;
            return dx < .115f && y > Head * .68f ? Hit.Critical : Hit.Body;
        }
        public int Hurt(int power, Hit zone)
        {
            float scale = zone switch { Hit.Graze => .42f, Hit.Body => 1, Hit.Critical => 1.36f, Hit.Head => 2, Hit.Blast => 1, _ => 0 };
            int damage = Mathf.Min(health, Mathf.RoundToInt(power * scale * (1 - (zone == Hit.Head ? headGuard : bodyGuard))));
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
            if (cool > 0 || reload > 0 || ammo <= 0) return false;
            cool = 1 / spec.rate; if (--ammo == 0) reload = spec.reload; return true;
        }
    }
    public class Duel
    {
        public const float Distance = 21;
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
        public bool Locked => phase == Phase.Defense && shotIn <= .45f;
        public Action<Phase> changed;
        public Action<bool, Vector2, Hit, int, Barrier> impact;
        public Action<int, float> pickup;
        public Action<bool> fire;
        public Action<Barrier, Vector2> splashImpact;
        readonly System.Random random;
        readonly CayBook book;
        readonly int power;
        float plan, destination, duck, offset;
        float Roll() => (float)random.NextDouble();
        public Duel(CayBook data, Profile p, int mission, int seed)
        {
            book = data; level = data.missions[mission]; random = new System.Random(seed);
            player = new Fighter(data.hp[p.actor] + (p.vest ? 8 * p.bags[4].Rank : 0));
            player.bodyGuard = p.vest ? p.Guard(data, 4) : 0; player.headGuard = p.helmet ? p.Guard(data, 3) : 0;
            enemy = new Fighter(level.health); gun = new Magazine(data.items[p.rifle]); power = p.Power(data, p.rifle);
            for (int i = 0; i < 2; i++)
            {
                bool home = i == 0;
                int sign = (home ? -1 : 1) * (level.layout == 1 ? -1 : 1);
                void Add(Prop type, float x, float w, float h, int hp) => props.Add(new Barrier(type, home, x * sign, w, h, hp));
                Wall(home, -1.425f * sign, level.layout == 2 ? .56f : .67f, level.layout == 2 ? 7 : 5);
                Add(Prop.Crate, 1.28f, 1.33f, 1.02f, data.wood);
                Add(Prop.Barrel, -2.84f, .78f, 1.15f, 1);
                if (level.layout == 1) Add(Prop.Crate, 2.75f, 1.38f, 1.4f, data.wood);
                if (level.layout == 2) Wall(home, 2.75f * sign, .51f, 7);
                if (level.layout == 2) Add(Prop.Crate, 0, 1.13f, .74f, data.wood);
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
                    if (s.home == b.home && s.kind == b.kind && s.hp > 0 && s.bottom < b.bottom - .001f
                        && Mathf.Abs(s.x - b.x) < (s.width + b.width) * .49f)
                        floor = Mathf.Max(floor, s.Top);
                if (b.bottom <= floor + .0001f) { b.fallSpeed = 0; continue; }
                b.fallSpeed += 14 * dt;
                b.bottom = Mathf.Max(floor, b.bottom - b.fallSpeed * dt);
                if (b.bottom > floor) settling = true;
                else b.fallSpeed = 0;
            }
        }
        void Switch(Phase next)
        {
            phase = next; left = next switch { Phase.Intro => 2.1f, Phase.Hide => 2.2f, Phase.Finish => 2.25f, _ => level.duration };
            enemy.speed = 0; enemy.crouch = false;
            if (next != Phase.Defense) player.speed = 0;
            player.crouch = next == Phase.Hide || next == Phase.Defense;
            if (next == Phase.Attack) { plan = round == 0 ? 1.25f : .48f; destination = enemy.x; duck = 0; }
            if (next == Phase.Defense) { round++; SetTarget(); }
            changed?.Invoke(next);
        }
        void SetTarget()
        {
            shotIn = level.interval; offset = (Roll() * 2 - 1) * level.error;
            mark = new Vector2(player.x + offset, Roll() < .19f ? 1.06f : .71f);
        }
        public void Tick(float dt, float move)
        {
            if (dt <= 0) return;
            left = Mathf.Max(0, left - dt);
            if (settling) Settle(dt);
            if (phase == Phase.Finish) return;
            gun.Tick(dt);
            if (phase == Phase.Attack) Evade(dt);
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
                player.x = Mathf.Clamp(prev + travel, -3.35f, 3.35f);
                player.speed = Mathf.Abs(player.x) >= 3.35f ? 0 : nextSpeed;
                for (int i = pickups.Count - 1; i >= 0; i--) if (Mathf.Abs(player.x - pickups[i]) < .39f)
                    {
                        float x = pickups[i]; pickups.RemoveAt(i); claimed += 20; pickup?.Invoke(20, x);
                    }
                if (phase == Phase.Defense)
                {
                    if (!Locked) mark.x = player.x + offset;
                    shotIn -= dt;
                    if (shotIn <= 0)
                    {
                        fire?.Invoke(false); Resolve(true, mark, level.damage);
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
                    if (b.home || b.flank || b.hp <= 0 || b.kind == Prop.Barrel || Mathf.Abs(b.x - enemy.x) < .48f) continue;
                    float v = Roll() + b.Top - .14f * Mathf.Abs(b.x - enemy.x);
                    if (v > score) { score = v; best = b; }
                }
                destination = best != null && Roll() < .77f ? best.x : Roll() * 5.8f - 2.9f;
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
            shots++; fire?.Invoke(true); Resolve(false, aim, power); return true;
        }
        public static int Splash(int strength, float distance, float radius) => Mathf.RoundToInt(strength * Mathf.Clamp01(1 - distance / radius));
        void Resolve(bool home, Vector2 aim, int strength)
        {
            Fighter victim = home ? player : enemy;
            Hit hit = victim.Zone(aim);
            Barrier block = null;
            foreach (var b in props) if (b.home == home && b.Contains(aim)) { block = b; break; }
            if (block != null)
            {
                // Even a max-rank rifle must fracture fresh cover before removing it.
                int minimum = block.kind != Prop.Barrel && block.hp == block.max ? 1 : 0;
                block.hp = Mathf.Max(minimum, block.hp - strength); hit = Hit.Cover;
                if (block.hp == 0) settling = true;
                if (block.kind == Prop.Barrel)
                {
                    hit = Hit.Blast; strength = Splash(book.blastDamage, Mathf.Abs(victim.x - block.x), book.blastRadius);
                    foreach (var b in props) if (b.home == home && b.hp > 0)
                        {
                            var center = new Vector2(b.x, b.bottom + b.height * .5f);
                            int splash = Splash(book.blastDamage, Vector2.Distance(center, new Vector2(block.x, .58f)), book.blastRadius);
                            if (splash > 0) { b.hp = Mathf.Max(0, b.hp - splash); splashImpact?.Invoke(b, center); }
                        }
                }
            }
            int dealt = victim.Hurt(strength, hit);
            impact?.Invoke(home, aim, hit, dealt, block);
            if (victim.health == 0) Switch(Phase.Finish);
        }
    }
}
