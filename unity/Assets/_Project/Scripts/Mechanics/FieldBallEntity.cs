using UnityEngine;

namespace HamsterPusher.Mechanics
{
    /// <summary>
    /// フィールド上を転がるゴールデン・オーブ（ボール）エンティティ。
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class FieldBallEntity : MonoBehaviour
    {
        private Rigidbody _rb;
        public Rigidbody Body => _rb;
        public bool IsActiveInField { get; private set; }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
        }

        public void Activate(Vector3 position, Vector3 initialVelocity)
        {
            IsActiveInField = true;
            transform.SetPositionAndRotation(position, Random.rotation);
            gameObject.SetActive(true);

            _rb.isKinematic = false;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _rb.linearVelocity = initialVelocity;
            _rb.angularVelocity = Random.insideUnitSphere * 1.5f;
        }

        public void Deactivate()
        {
            IsActiveInField = false;
            if (_rb != null)
            {
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
            }
            gameObject.SetActive(false);
        }
    }
}
