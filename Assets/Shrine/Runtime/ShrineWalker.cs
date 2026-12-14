using UnityEngine;

namespace Palebell
{
    public sealed class ShrineWalker : MonoBehaviour
    {
        private enum Facing { Down, Up, Side }

        [SerializeField] private Transform visual;
        [SerializeField] private Transform leftFoot;
        [SerializeField] private Transform rightFoot;
        [SerializeField] private Transform leftArm;
        [SerializeField] private Transform rightArm;
        [SerializeField] private GameObject front;
        [SerializeField] private GameObject back;
        [SerializeField] private GameObject side;
        [SerializeField] private GameObject sword;
        [SerializeField] private GameObject coat;

        private Vector3 leftRest;
        private Vector3 rightRest;
        private Vector3 leftArmRest;
        private Vector3 rightArmRest;
        private Vector2 lastPosition;
        private float stride;
        private float blend;
        private Facing facing;

        public void Bind(Transform figure, Transform left, Transform right, Transform armLeft, Transform armRight,
            GameObject frontView, GameObject backView, GameObject sideView, GameObject blade, GameObject cloak)
        {
            visual = figure;
            leftFoot = left;
            rightFoot = right;
            leftArm = armLeft;
            rightArm = armRight;
            front = frontView;
            back = backView;
            side = sideView;
            sword = blade;
            coat = cloak;
        }

        private void Awake()
        {
            leftRest = leftFoot.localPosition;
            rightRest = rightFoot.localPosition;
            leftArmRest = leftArm.localPosition;
            rightArmRest = rightArm.localPosition;
            ResetMotion();
        }

        internal void ResetMotion()
        {
            lastPosition = transform.position;
            stride = 0;
            blend = 0;
            visual.localPosition = Vector3.zero;
            ApplyFacing(Facing.Down, 1);
        }

        internal void ShowEquipment(bool hasSword, bool hasCoat)
        {
            sword.SetActive(hasSword);
            coat.SetActive(hasCoat);
        }

        private void LateUpdate()
        {
            Vector2 position = transform.position;
            var motion = position - lastPosition;
            lastPosition = position;
            var moving = motion.sqrMagnitude > 0.000002f;

            if (moving)
            {
                if (Mathf.Abs(motion.y) > Mathf.Abs(motion.x))
                    ApplyFacing(motion.y > 0 ? Facing.Up : Facing.Down, 1);
                else
                    ApplyFacing(Facing.Side, Mathf.Sign(motion.x));
            }

            blend = Mathf.MoveTowards(blend, moving ? 1f : 0f, Time.deltaTime * 10f);
            stride += Time.deltaTime * 16f * blend;
            var step = Mathf.Sin(stride) * blend;
            var footSwing = facing == Facing.Side ? new Vector3(0.06f, 0.044f) : new Vector3(0, 0.093f);
            var armSwing = facing == Facing.Side ? new Vector3(0.045f, 0.042f) : new Vector3(0, 0.062f);
            leftFoot.localPosition = leftRest + footSwing * step;
            rightFoot.localPosition = rightRest - footSwing * step;
            leftArm.localPosition = leftArmRest - armSwing * step;
            rightArm.localPosition = rightArmRest + armSwing * step;
            visual.localPosition = Vector3.up * (Mathf.Abs(step) * 0.066f + Mathf.Sin(Time.time * 2.8f) * 0.02f * (1f - blend));
        }

        private void ApplyFacing(Facing direction, float horizontal)
        {
            if (facing != direction)
            {
                front.SetActive(direction == Facing.Down);
                back.SetActive(direction == Facing.Up);
                side.SetActive(direction == Facing.Side);
                facing = direction;
            }

            var scale = new Vector3(horizontal, 1, 1);
            if (visual.localScale != scale)
                visual.localScale = scale;
        }
    }
}
