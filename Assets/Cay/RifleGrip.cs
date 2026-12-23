using UnityEngine;
namespace Cay
{
    [RequireComponent(typeof(Animator))]
    public class RifleGrip : MonoBehaviour
    {
        public Animator rig;
        public Transform head, chest;
        public bool aiming, braced, heavy;
        public float aimWeight { get; private set; }
        float weight;
        void OnAnimatorIK(int layer)
        {
            if (!rig || !head) return;
            weight = Mathf.MoveTowards(weight, aiming || braced ? 1 : 0, Time.deltaTime * 9);
            aimWeight = Mathf.MoveTowards(aimWeight, aiming ? 1 : 0, Time.deltaTime * 9);
            if (weight <= 0) return;
            var basePoint = head.position + transform.right * .074f - transform.up * .171f;
            // Keep the fore-end outside the vest while retaining animated elbow bends.
            var carry = chest.position + transform.forward * (heavy ? .32f : .262f);
            void Pin(AvatarIKGoal goal, Vector3 offset, Vector3 low)
            {
                rig.SetIKPositionWeight(goal, weight);
                rig.SetIKPosition(goal, Vector3.Lerp(carry + transform.rotation * low, basePoint + transform.rotation * offset, aimWeight));
            }
            Pin(AvatarIKGoal.RightHand, new Vector3(.043f, -.018f, .198f), new Vector3(.14f, -.017f, 0));
            Pin(AvatarIKGoal.LeftHand, new Vector3(-.045f, .002f, .457f), new Vector3(-.132f, .012f, .122f));
        }
    }
}
