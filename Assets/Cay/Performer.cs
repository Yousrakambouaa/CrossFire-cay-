using UnityEngine;
namespace Cay
{
    public sealed class Performer
    {
        public readonly Transform root, rifle, head;
        public readonly Animator anim;
        public Vector3 Muzzle => grip.Muzzle;
        readonly Transform torso;
        readonly RifleGrip grip;
        readonly Footwork feet;
        bool duck;
        float transition;
        string pose;
        float hold;
        public Performer(CayBook book, Transform parent, int actor, int weapon, bool helm, bool vest)
        {
            root = Object.Instantiate(book.Model(book.cast[actor]), parent).transform;
            root.localScale = Vector3.one * 1.82f;
            anim = root.GetComponent<Animator>(); anim.Rebind(); anim.Update(0);
            Transform Bone(HumanBodyBones bone) => anim.GetBoneTransform(bone);
            head = Bone(HumanBodyBones.Head);
            torso = Bone(HumanBodyBones.Chest) ?? Bone(HumanBodyBones.Spine);
            rifle = Object.Instantiate(book.Model(book.items[weapon].model), root).transform;
            rifle.localScale = Vector3.one * (weapon == 2 ? .581f : .639f);
            feet = root.gameObject.AddComponent<Footwork>();
            feet.Initialize(anim);
            grip = root.gameObject.AddComponent<RifleGrip>();
            grip.Initialize(anim, rifle, head, torso, actor, weapon);
            if (helm) Attach(book.Model("Protective helmet"), head, new Vector3(0, actor == 3 ? .053f : .031f, .009f), new Vector3(.282f, .278f, .318f));
            if (vest) Attach(book.Model("Body armor"), torso, new Vector3(0, -.134f, 0), actor switch
            {
                2 => new Vector3(.713f, .489f, .746f),
                3 => new Vector3(.493f, .435f, .635f),
                _ => new Vector3(.571f, .447f, .67f)
            });
            Pose("Rifle Idle", 0);
            grip.Align(0);
        }
        void Attach(GameObject template, Transform bone, Vector3 offset, Vector3 size)
        {
            var piece = Object.Instantiate(template, root).transform;
            piece.position = bone.position + root.rotation * offset; piece.rotation = root.rotation;
            piece.localScale = size / root.localScale.x; piece.SetParent(bone, true);
        }
        public void Pose(string name, float blend = .13f, float lockFor = 0)
        {
            if (name == pose && lockFor == 0) return;
            pose = name;
            hold = lockFor;
            anim.speed = 1;
            feet.Pose(name);
            grip.Pose(name);
            anim.CrossFadeInFixedTime(name, blend, 0, 0);
        }
        public void Update(Fighter f, bool away, bool finished, bool attacking, float dt)
        {
            root.position = new Vector3(f.x, 0, away ? Duel.Distance : 0);
            root.rotation = Quaternion.Euler(0, away ? 180 : 0, 0);
            if (finished)
            {
                Pose(f.health > 0 ? "Victory Idle" : "Death", .1f);
                rifle.gameObject.SetActive(false); return;
            }
            float v = away ? -f.speed : f.speed;
            float speed = Mathf.Abs(v);
            bool moving = speed > .035f;
            if (duck != f.crouch)
            {
                duck = f.crouch;
                transition = duck ? .28f : .32f;
                hold = 0;
            }
            feet.Travel(v, duck);
            // A hit can play over moving legs. Input and foot placement keep running.
            if ((hold -= dt) > 0) return;
            if (moving)
            {
                transition = 0;
                string step = duck ? "Crouch Walk Strafe " : speed > 1.8f ? "Run " : "Strafe ";
                string state = step + (v > 0 ? "Right" : "Left");
                Pose(state, .085f);
                float duration = duck ? 1 : speed > 1.8f ? .5f : v > 0 ? 46f / 30 : 31f / 30;
                anim.speed = Mathf.Clamp(duration * speed / Footwork.CycleLength(speed), .4f, 2.65f);
                return;
            }
            if ((transition -= dt) > 0)
            {
                Pose(duck ? "Stand To Crouch" : "Crouch To Standing With Rifle", .08f);
                anim.speed = duck ? 1.85f : 1.65f;
                return;
            }
            Pose(duck ? "Idle Crouching" : attacking ? "Rifle Aiming Idle" : "Rifle Idle");
        }
        public void Sight(Vector3? target) => grip.Sight(target);
        public Transform ImpactBone(Fighter fighter, Vector3 point, Hit hit)
        {
            if (hit == Hit.Head || hit == Hit.Graze && point.y >= fighter.Head - .16f) return head;
            return point.y < fighter.Head * .45f ? root : torso;
        }
        // The duel scores against a plane. A strafe or lean can move the visible
        // anatomy away from it, most noticeably in the close-up at bullet arrival.
        public Vector3 Contact(Fighter fighter, Vector3 point, Hit hit)
        {
            if (ImpactBone(fighter, point, hit) == head)
            {
                var center = head.position + Vector3.up * .065f;
                return center + Vector3.ClampMagnitude(new Vector3(point.x - fighter.x, point.y - fighter.Head, 0), .085f);
            }
            if (point.y < fighter.Head * .45f) return point;
            var hip = anim.GetBoneTransform(HumanBodyBones.Hips);
            Vector3 axis = Vector3.Lerp(hip.position, torso.position, Mathf.InverseLerp(hip.position.y, torso.position.y, point.y));
            return new Vector3(axis.x + Mathf.Clamp(point.x - fighter.x, -.155f, .155f), point.y, axis.z);
        }
        public void Fire(float strength)
        {
            Pose("Firing Rifle", .025f, .17f);
            grip.Fire(strength);
        }
        public void Align() => Align(Time.deltaTime);
        public void Align(float dt)
        {
            if (!rifle.gameObject.activeSelf) return;
            grip.Align(dt);
        }
    }
}
