using UnityEngine;

namespace Cay
{
    // Solve once after the Animator and its transitions, in world metres.
    [DefaultExecutionOrder(100)]
    public sealed class RifleGrip : MonoBehaviour
    {
        Transform root, head, chest, rifle, animatedWrist;
        Animator animator;
        Arm trigger, support;
        SkinnedMeshRenderer skin;
        Mesh original, armedMesh;
        bool heavy;
        float stockHeight;
        // Measured muzzle rims in world metres, relative to the scaled rifle pivot.
        Vector3 rim, barrelOffset;
        public Vector3 Muzzle => rifle.position + rifle.rotation * rim;
        Vector3? sight;
        float impulse = 1;
        public void Sight(Vector3? point) => sight = point;
        public void Fire(float strength) { impulse = strength; recoil = 1; }
        string pose;
        float aim, reload, recoil;
        static GripLibrary library;

        sealed class Arm
        {
            readonly Transform shoulder, elbow, wrist, heel;
            readonly float upper, lower;
            readonly int sign;
            public readonly Vector3 contact;
            public readonly SkinnedMeshRenderer palm;

            public Arm(Animator anim, bool right, Vector3 contact, Mesh hand, Material paint)
            {
                this.contact = contact * .001f;
                sign = right ? 1 : -1;
                shoulder = anim.GetBoneTransform(right ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm);
                elbow = anim.GetBoneTransform(right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);
                wrist = anim.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
                upper = Vector3.Distance(shoulder.position, elbow.position);
                lower = Vector3.Distance(elbow.position, wrist.position);
                palm = new GameObject(right ? "Trigger hand" : "Support hand").AddComponent<SkinnedMeshRenderer>();
                palm.transform.SetParent(wrist, true);
                heel = new GameObject("Wrist blend").transform;
                heel.SetParent(palm.transform, false);
                palm.rootBone = palm.transform; palm.bones = new[] { palm.transform, heel };
                palm.sharedMesh = hand; palm.sharedMaterial = paint; palm.updateWhenOffscreen = true;
            }

            public void Limit(ref Vector3 origin, Quaternion rotation)
            {
                Vector3 d = origin + rotation * contact - shoulder.position;
                origin += Vector3.ClampMagnitude(d, upper + lower - .009f) - d;
            }

            public void Solve(Vector3 origin, Quaternion rotation, Transform root)
            {
                Vector3 goal = origin + rotation * contact;
                Vector3 delta = goal - shoulder.position;
                float length = Mathf.Max(.001f, delta.magnitude);
                Vector3 axis = delta / length;
                float along = (upper * upper - lower * lower + length * length) / (2 * length);
                float height = Mathf.Sqrt(Mathf.Max(0, upper * upper - along * along));
                // Retain some of the clip's elbow swing while keeping a consistent bend plane.
                var hint = root.right * (sign * .68f) - root.up - root.forward * .38f;
                hint += (elbow.position - shoulder.position) * 1.25f;
                var bend = Vector3.ProjectOnPlane(hint, axis).normalized;
                var joint = shoulder.position + axis * along + bend * height;
                shoulder.rotation = Quaternion.FromToRotation(elbow.position - shoulder.position, joint - shoulder.position) * shoulder.rotation;
                elbow.rotation = Quaternion.FromToRotation(wrist.position - elbow.position, goal - elbow.position) * elbow.rotation;
                wrist.rotation = rotation * Quaternion.Euler(90, 0, sign * 90);
                palm.transform.localRotation = Quaternion.Inverse(Quaternion.Euler(90, 0, sign * 90));
                palm.transform.localPosition = Vector3.zero;
                // Blend the heel into the forearm without moving any finger contacts.
                var turn = Quaternion.FromToRotation(rotation * Vector3.forward, wrist.position - elbow.position);
                heel.rotation = Quaternion.RotateTowards(Quaternion.identity, turn, 68) * rotation;
            }
        }

        public void Initialize(Animator anim, Transform rifle, Transform head, Transform chest, int actor, int weapon)
        {
            animator = anim; root = anim.transform; this.rifle = rifle; this.head = head; this.chest = chest;
            animatedWrist = anim.GetBoneTransform(HumanBodyBones.RightHand);
            heavy = actor == 2;
            rim = weapon switch
            {
                0 => new Vector3(-.582f, .173f, -.019f),
                1 => new Vector3(-.582f, .186f, -.010f),
                _ => new Vector3(-.529f, .369f, -.046f)
            };
            barrelOffset = Quaternion.Euler(0, 90, 0) * rim;
            if (!library) library = Resources.Load<GripLibrary>("GripLibrary");
            skin = root.GetComponentInChildren<SkinnedMeshRenderer>();
            original = skin.sharedMesh; skin.sharedMesh = armedMesh = library.sleeves[actor];
            // Grip offsets relative to the actual imported rifle pivot (mm).
            var (back, front) = weapon switch
            {
                0 => (new Vector3(38, 49, -411), new Vector3(-66, 70, -42)),
                1 => (new Vector3(43, 45, -430), new Vector3(-55, 77, -40)),
                _ => (new Vector3(8, 42, -376), new Vector3(-95, 148, -31))
            };
            stockHeight = weapon == 2 ? .165f : weapon == 1 ? .133f : .107f;
            int index = 6 * actor + 2 * weapon;
            trigger = new Arm(anim, true, back, library.hands[index], library.paint[actor]);
            support = new Arm(anim, false, front, library.hands[index + 1], library.paint[actor]);
        }

        public void Pose(string state)
        {
            pose = state;
            if (state == "Firing Rifle") recoil = 1;
            bool armed = state != "Death" && state != "Victory Idle";
            if (armed != trigger.palm.enabled)
            {
                skin.sharedMesh = armed ? armedMesh : original;
                trigger.palm.enabled = support.palm.enabled = armed;
                aim = reload = recoil = 0;
            }
        }

        // The normal game, the Crew preview and live animation reviews all use
        // the same post-animation pass. Manual clip sampling supplies its own dt.
        void LateUpdate()
        {
            if (!animator.enabled || !rifle.gameObject.activeSelf) return;
            if (sight.HasValue)
            {
                Vector3 direction = (sight.Value - chest.position).normalized;
                Quaternion turn = Quaternion.FromToRotation(root.forward, direction);
                chest.rotation = Quaternion.Slerp(Quaternion.identity, turn, .62f * aim) * chest.rotation;
            }
            Align(Time.deltaTime);
        }

        public void Align(float dt)
        {
            if (!trigger.palm.enabled) return;

            aim = Mathf.MoveTowards(aim, pose == "Rifle Aiming Idle" || pose == "Firing Rifle" ? 1 : 0, dt * 8);
            reload = Mathf.MoveTowards(reload, pose == "Reloading" ? 1 : 0, dt * 6);
            var state = animator.IsInTransition(0) ? animator.GetNextAnimatorStateInfo(0) : animator.GetCurrentAnimatorStateInfo(0);
            float progress = state.normalizedTime;
            float draw = reload * Mathf.Sin(Mathf.PI * Mathf.Clamp01(progress));
            // Carry the animated shoulder movement through the draw and return.
            var animated = root.InverseTransformDirection(animatedWrist.position - chest.position);
            float lift = Mathf.Clamp(animated.y, -.13f, .13f) * reload;
            float t = Mathf.SmoothStep(0, 1, aim);
            var q = root.rotation * Quaternion.Euler(-2 - 15 * draw - 3 * recoil, Mathf.Lerp(-61, 0, t), -22 * draw);
            var low = chest.position + root.rotation * new Vector3(.148f, -.032f + .05f * draw + lift * .5f, heavy ? .31f : .26f);
            var high = head.position + root.rotation * new Vector3(.123f, -.123f - stockHeight, .099f);
            Vector3 anchor = Vector3.Lerp(low, high, t);
            if (sight.HasValue)
            {
                Vector3 direction = (sight.Value - anchor).normalized;
                var aimed = Quaternion.LookRotation(direction, Vector3.up);
                // Account for the offset from the trigger contact to the barrel axis.
                var barrel = barrelOffset - trigger.contact;
                aimed = Quaternion.LookRotation(sight.Value - anchor - aimed * barrel, Vector3.up);
                q = Quaternion.Slerp(q, aimed, t);
            }
            Vector3 origin = anchor - q * (trigger.contact + Vector3.forward * (.022f * recoil * impulse));
            for (int i = 0; i < 4; i++) { support.Limit(ref origin, q); trigger.Limit(ref origin, q); }
            if (sight.HasValue && t > .999f)
            {
                // The shoulder limits can move the stock. Re-sight from the constrained muzzle.
                var axis = q * Vector3.forward;
                var correction = Quaternion.FromToRotation(axis, sight.Value - origin - q * barrelOffset);
                q = correction * q;
            }
            rifle.SetPositionAndRotation(origin, q * Quaternion.Euler(0, 90, 0));
            trigger.Solve(origin, q, root); support.Solve(origin, q, root);
            trigger.palm.SetBlendShapeWeight(0, recoil * 100);
            recoil = Mathf.MoveTowards(recoil, 0, dt * 6);
        }
    }
}
