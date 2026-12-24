using UnityEngine;

namespace Cay
{
    // The arena is level. Solve in metres relative to the fighter's facing,
    // after Humanoid retargeting and before RifleGrip's LateUpdate.
    [DefaultExecutionOrder(50)]
    public sealed class Footwork : MonoBehaviour
    {
        Animator animator;
        Transform hips, head;
        Quaternion headBind;
        Leg left, right;
        string pose;
        float crouch, motion, phase, lastX, velocity, stand, stride, leanWeight;
        bool low, initialized, moving;

        sealed class Leg
        {
            readonly Transform thigh, shin, boot, toe;
            readonly Quaternion thighFrame, shinFrame, bootFrame, toeLocal;
            readonly Vector3 calfOffset, ankleOffset;
            readonly float upper, lower, floor, sign;
            Vector2 offset, landing;
            float settle;
            public float Height => upper + lower + floor;
            Vector3 target;

            public Leg(Animator a, bool right, System.Func<Transform, Matrix4x4> bind, float sole)
            {
                sign = right ? 1 : -1;
                thigh = a.GetBoneTransform(right ? HumanBodyBones.RightUpperLeg : HumanBodyBones.LeftUpperLeg);
                shin = a.GetBoneTransform(right ? HumanBodyBones.RightLowerLeg : HumanBodyBones.LeftLowerLeg);
                boot = a.GetBoneTransform(right ? HumanBodyBones.RightFoot : HumanBodyBones.LeftFoot);
                toe = a.GetBoneTransform(right ? HumanBodyBones.RightToes : HumanBodyBones.LeftToes);
                var t = bind(thigh); var s = bind(shin); var b = bind(boot);
                calfOffset = (t.inverse * s).GetColumn(3);
                ankleOffset = (s.inverse * b).GetColumn(3);
                float scale = a.transform.lossyScale.x;
                upper = calfOffset.magnitude * scale; lower = ankleOffset.magnitude * scale;
                floor = (b.m13 - sole) * scale;
                // Store each model's bone roll relative to the bend plane in its T pose.
                Quaternion Basis(Matrix4x4 bone, Matrix4x4 end)
                {
                    Vector3 axis = end.GetColumn(3) - bone.GetColumn(3);
                    return Quaternion.Inverse(Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.right, axis), axis)) * bone.rotation;
                }
                thighFrame = Basis(t, s); shinFrame = Basis(s, b);
                bootFrame = b.rotation;
                if (toe) toeLocal = Quaternion.Inverse(b.rotation) * bind(toe).rotation;
            }

            public void Place(Transform root, float cycle, float length, float speed, float weight, bool moving, bool stopping, float dt)
            {
                if (moving)
                {
                    // A linear support segment cancels root travel exactly.
                    // The swing curve matches its velocity at lift-off and touch-down.
                    float p = Mathf.Repeat(cycle + .5f, 1) - .5f;
                    float contact = .15f / length;
                    float t = Mathf.Abs(p);
                    float roll = .068f / length;
                    float u = Mathf.Clamp01((t - contact) / (.5f - contact));
                    float swing = Mathf.InverseLerp(contact + roll, .5f, t);
                    float ease = Mathf.Clamp01((t - contact) / roll);
                    float reach = Mathf.Min(t, contact) * length + .068f * ease * (1 - .5f * ease);
                    float x = -Mathf.Sign(p) * reach * (1 - Mathf.SmoothStep(0, 1, swing));
                    // Keep the passing foot low at walking pace.
                    float lift = Mathf.Sin(.5f * Mathf.PI * u);
                    lift = Mathf.Lerp(lift * lift, lift, speed / Duel.DodgeSpeed);
                    // Lift as soon as the foot starts to roll out of contact.
                    float rise = .011f * ease * ease * (3 - 2 * ease);
                    offset = new Vector2(x, weight * (rise + lift * lift * lift * Mathf.Lerp(.063f, .134f, speed / Duel.DodgeSpeed)));
                }
                else
                {
                    if (stopping) { landing = offset; settle = 0; }
                    settle = Mathf.Min(1, settle + dt * 7.5f);
                    offset = landing * (1 - Mathf.SmoothStep(0, 1, settle));
                    // A foot already in flight lands directly, without a second hop.
                    float clearance = Mathf.Sin(settle * Mathf.PI) * Mathf.Min(.029f, Mathf.Abs(landing.x) * .32f);
                    offset.y = Mathf.Max(offset.y, clearance);
                }
                target = root.position + root.rotation * new Vector3(sign * .219f + offset.x, floor + offset.y, -sign * .122f);
            }

            public float Drop()
            {
                var d = thigh.position - target;
                float reach = upper + lower - .006f;
                return d.y - Mathf.Sqrt(Mathf.Max(0, reach * reach - d.x * d.x - d.z * d.z));
            }

            public void Solve(Transform root, float stance)
            {
                shin.localPosition = calfOffset; boot.localPosition = ankleOffset;
                Vector3 d = target - thigh.position;
                float distance = Mathf.Max(.001f, d.magnitude);
                var axis = d / distance;
                var pole = root.forward + root.right * (sign * Mathf.Lerp(.15f, .39f, stance));
                var bend = Vector3.ProjectOnPlane(pole, axis).normalized;
                var normal = Vector3.Cross(bend, axis).normalized;
                float along = (distance * distance + upper * upper - lower * lower) / (2 * distance);
                var knee = thigh.position + along * axis + bend * Mathf.Sqrt(Mathf.Max(0, upper * upper - along * along));
                thigh.rotation = Quaternion.LookRotation(normal, knee - thigh.position) * thighFrame;
                shin.rotation = Quaternion.LookRotation(normal, target - knee) * shinFrame;
                boot.rotation = root.rotation * Quaternion.Euler(0, sign * 6, 0) * bootFrame;
                if (toe) toe.localRotation = toeLocal;
            }
        }

        public void Initialize(Animator a)
        {
            animator = a;
            hips = a.GetBoneTransform(HumanBodyBones.Hips);
            head = a.GetBoneTransform(HumanBodyBones.Head);
            var skin = a.GetComponentInChildren<SkinnedMeshRenderer>();
            var bones = skin.bones; var mesh = skin.sharedMesh; var poses = mesh.bindposes;
            var origin = poses[System.Array.IndexOf(bones, hips)];
            Matrix4x4 Bind(Transform bone) => origin * poses[System.Array.IndexOf(bones, bone)].inverse;
            headBind = Bind(head).rotation;
            float l = 0, r = 0;
            foreach (var point in mesh.vertices)
            {
                Vector3 v = origin.MultiplyPoint3x4(point);
                if (v.x < 0) l = Mathf.Min(l, v.y); else r = Mathf.Min(r, v.y);
            }
            left = new Leg(a, false, Bind, l);
            right = new Leg(a, true, Bind, r);
            stand = (left.Height + right.Height) * .5f + .021f;
        }

        public void Pose(string name)
        {
            pose = name;
            if (name != "Hit Reaction" && name != "Reloading")
                low = name == "Idle Crouching" || name.StartsWith("Crouch Walk") || name == "Stand To Crouch";
        }

        public void Travel(float speed, bool duck)
        {
            low = duck;
            velocity = speed;
        }

        public static float CycleLength(float speed) => Mathf.Lerp(1.07f, 1.98f, Mathf.InverseLerp(.65f, Duel.DodgeSpeed, speed));

        void LateUpdate()
        {
            if (!animator.enabled || pose == "Death" || pose == "Victory Idle" || pose == "Walking" || pose == "Rifle Run") return;
            float dt = Time.deltaTime;
            if (dt <= 0 && !initialized) return;
            float x = transform.position.x;
            float distance = initialized ? (x - lastX) * transform.right.x : 0;
            initialized = true; lastX = x;
            bool walking = dt > 0 ? Mathf.Abs(distance) > .00001f || Mathf.Abs(velocity) > .035f : moving;
            float speed = dt > 0 ? Mathf.Abs(distance) / dt : 0;
            if (dt > 0 && walking)
            {
                if (!moving) { phase = distance > 0 ? 0 : .5f; stride = CycleLength(Mathf.Max(speed, Mathf.Abs(velocity))); }
                // Change cadence around the current support foot without shifting its plant.
                float next = Mathf.MoveTowards(stride, CycleLength(speed), dt * 5);
                float support = Mathf.Round(phase * 2) * .5f;
                float relative = phase - support;
                float plant = 1 - Mathf.InverseLerp(.15f, stride * .25f, Mathf.Abs(relative) * stride);
                phase += relative * (stride / next - 1) * plant;
                stride = next;
                phase = Mathf.Repeat(phase + distance / stride, 1);
            }
            motion = Mathf.MoveTowards(motion, walking ? 1 : 0, dt * 8);
            crouch = Mathf.MoveTowards(crouch, low ? 1 : 0, dt * 3.8f);
            float stance = Mathf.SmoothStep(0, 1, crouch);
            if (dt > 0)
            {
                left.Place(transform, phase, stride, speed, motion, walking, moving && !walking, dt);
                right.Place(transform, phase + .5f, stride, speed, motion, walking, moving && !walking, dt);
                moving = walking;
            }

            // Preserve the clip's upper-body acting while bounding the pelvis
            // drift introduced by sideways Mixamo takes and asymmetric crouches.
            Quaternion facing = transform.rotation;
            var body = Quaternion.Inverse(facing) * (head.position - hips.position);
            var local = Quaternion.Inverse(facing) * (hips.position - transform.position);
            float control = Mathf.Max(stance, motion);
            leanWeight = Mathf.MoveTowards(leanWeight, dt > 0 ? Mathf.Clamp(distance / dt / Duel.DodgeSpeed, -1, 1) : leanWeight, dt * 12);
            float tilt = Mathf.Clamp(body.x, -.036f, .036f) + leanWeight * .068f;
            var lean = new Vector3(tilt, .48f, Mathf.Lerp(.042f, .19f, stance));
            var straighten = Quaternion.FromToRotation(body, lean);
            hips.rotation = facing * Quaternion.Slerp(Quaternion.identity, straighten, control) * Quaternion.Inverse(facing) * hips.rotation;
            // Keep the gaze downrange through low sideways takes.
            head.rotation = Quaternion.Slerp(head.rotation, facing * headBind, control * .75f);
            float bob = -motion * .015f * Mathf.Cos(phase * 4 * Mathf.PI);
            float y = Mathf.Lerp(stand - .071f * motion, .632f + .035f * motion, stance) + bob;
            hips.position = transform.position + facing * new Vector3(Mathf.Clamp(local.x, -.033f, .033f) + leanWeight * .022f, y, -.125f * stance);
            hips.position -= Vector3.up * Mathf.Max(0, Mathf.Max(left.Drop(), right.Drop()));
            left.Solve(transform, stance); right.Solve(transform, stance);
        }
    }
}
