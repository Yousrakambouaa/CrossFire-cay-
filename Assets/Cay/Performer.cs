using UnityEngine;
namespace Cay
{
    public sealed class Performer
    {
        public readonly Transform root, rifle, head;
        public readonly Animator anim;
        public Vector3 Muzzle => rifle.position + rifle.rotation * new Vector3(-.57f, .13f, 0);
        readonly Transform right, left, torso;
        readonly RifleGrip grip;
        readonly int weaponIndex;
        string pose;
        float hold;
        public Performer(CayBook book, Transform parent, int actor, int weapon, bool helm, bool vest)
        {
            root = Object.Instantiate(book.Model(book.cast[actor]), parent).transform;
            root.localScale = Vector3.one * 1.82f;
            anim = root.GetComponent<Animator>(); anim.Rebind(); anim.Update(0);
            Transform Bone(HumanBodyBones bone) => anim.GetBoneTransform(bone);
            head = Bone(HumanBodyBones.Head); right = Bone(HumanBodyBones.RightHand); left = Bone(HumanBodyBones.LeftHand);
            torso = Bone(HumanBodyBones.Chest) ?? Bone(HumanBodyBones.Spine);
            weaponIndex = weapon;
            grip = root.gameObject.AddComponent<RifleGrip>();
            grip.rig = anim;
            grip.head = head;
            grip.chest = torso;
            grip.heavy = actor == 2;
            rifle = Object.Instantiate(book.Model(book.items[weapon].model), root).transform;
            rifle.localScale = Vector3.one * (weapon == 2 ? .581f : .639f);
            if (helm) Attach(book.Model("Protective helmet"), head, new Vector3(0, actor == 3 ? .053f : .031f, .009f), new Vector3(.282f, .278f, .318f));
            if (vest) Attach(book.Model("Body armor"), torso, new Vector3(0, -.134f, 0), actor switch
            {
                2 => new Vector3(.713f, .489f, .746f),
                3 => new Vector3(.493f, .435f, .635f),
                _ => new Vector3(.571f, .447f, .67f)
            });
            Pose("Rifle Idle", 0);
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
            grip.aiming = name == "Rifle Aiming Idle" || name == "Firing Rifle";
            grip.braced = name == "Idle Crouching" || name.StartsWith("Crouch Walk") || name == "Rifle Idle";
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
            if ((hold -= dt) > 0) return;
            float v = away ? -f.speed : f.speed;
            string state = f.crouch ? "Idle Crouching" : attacking ? "Rifle Aiming Idle" : "Rifle Idle";
            if (Mathf.Abs(v) > .05f) state = (f.crouch ? "Crouch Walk Strafe " : Mathf.Abs(v) > 1.8f ? "Run " : "Strafe ") + (v > 0 ? "Right" : "Left");
            Pose(state);
        }
        public void Align()
        {
            if (!rifle.gameObject.activeSelf) return;
            var dir = left.position - right.position;
            dir -= Vector3.up * (dir.y * .42f);
            dir = Vector3.Lerp(dir, root.forward * .27f, grip.aimWeight * .84f);
            if (dir.sqrMagnitude < .004f) dir = root.forward;
            var aim = Quaternion.LookRotation(dir, root.up);
            rifle.rotation = aim * Quaternion.Euler(0, 90, 0);
            float offset = weaponIndex == 2 ? -.112f : weaponIndex == 1 ? -.072f : -.063f;
            rifle.position = right.position + aim * new Vector3(-.042f * grip.aimWeight, offset, .21f);
        }
    }
}
