using HamsterPusher.Config;
using UnityEngine;

namespace HamsterPusher.Mechanics
{
    public class TwoTierPusherController : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private PusherConfig config;

        [Header("Pusher Rigidbodies (Kinematic)")]
        [SerializeField] private Rigidbody upperPusherBody;
        [SerializeField] private Rigidbody lowerPusherBody;

        [Header("Direction")]
        [Tooltip("押し出し方向（通常は -Z が手前方向）")]
        [SerializeField] private Vector3 pushAxis = Vector3.back;

        private Vector3 _upperOriginPos;
        private Vector3 _lowerOriginPos;
        private float _elapsed;

        private void Awake()
        {
            pushAxis = pushAxis.sqrMagnitude > 0.0001f ? pushAxis.normalized : Vector3.back;

            if (upperPusherBody != null)
            {
                upperPusherBody.isKinematic = true;
                upperPusherBody.interpolation = RigidbodyInterpolation.Interpolate;
                _upperOriginPos = upperPusherBody.position;
            }

            if (lowerPusherBody != null)
            {
                lowerPusherBody.isKinematic = true;
                lowerPusherBody.interpolation = RigidbodyInterpolation.Interpolate;
                _lowerOriginPos = lowerPusherBody.position;
            }
        }

        private void FixedUpdate()
        {
            if (config == null) return;

            _elapsed += Time.fixedDeltaTime;
            float cycle = Mathf.Max(0.5f, config.upperCycleDuration);

            if (upperPusherBody != null)
            {
                float t = (_elapsed / cycle) % 1f;
                float normalizedOffset = config.upperMotionCurve != null
                    ? config.upperMotionCurve.Evaluate(t)
                    : 0.5f - 0.5f * Mathf.Cos(t * Mathf.PI * 2f);

                Vector3 targetPos = _upperOriginPos + pushAxis * (normalizedOffset * config.upperStrokeLength);
                upperPusherBody.MovePosition(targetPos);
            }

            if (lowerPusherBody != null && config.enableLowerPusherMotion && config.lowerStrokeLength > 0f)
            {
                float tLower = ((_elapsed / cycle) + config.lowerPhaseOffset) % 1f;
                float normalizedLower = config.upperMotionCurve != null
                    ? config.upperMotionCurve.Evaluate(tLower)
                    : 0.5f - 0.5f * Mathf.Cos(tLower * Mathf.PI * 2f);

                Vector3 targetLowerPos = _lowerOriginPos + pushAxis * (normalizedLower * config.lowerStrokeLength);
                lowerPusherBody.MovePosition(targetLowerPos);
            }
        }
    }
}
