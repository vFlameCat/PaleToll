using UnityEngine;

namespace Palebell
{
    public sealed class ShrineMotion : MonoBehaviour
    {
        [SerializeField] private float lift;
        [SerializeField] private float sway;
        [SerializeField] private float pulse;
        [SerializeField] private float speed;
        [SerializeField] private float phase;

        private Vector3 restPosition;
        private Quaternion restRotation;
        private Vector3 restScale;

        public void Bind(float liftAmount, float swayDegrees, float pulseAmount, float oscillations, float offset)
        {
            lift = liftAmount;
            sway = swayDegrees;
            pulse = pulseAmount;
            speed = oscillations;
            phase = offset;
        }

        private void Awake()
        {
            restPosition = transform.localPosition;
            restRotation = transform.localRotation;
            restScale = transform.localScale;
        }

        private void Update()
        {
            var oscillation = Mathf.Sin(Time.time * speed + phase);
            transform.localPosition = restPosition + Vector3.up * (oscillation * lift);
            transform.localRotation = restRotation * Quaternion.Euler(0, 0, oscillation * sway);
            transform.localScale = restScale * (1f + oscillation * pulse);
        }
    }
}
