using System.Collections.Generic;
using HamsterPusher.Config;
using UnityEngine;

namespace HamsterPusher.Mechanics
{
    [RequireComponent(typeof(Rigidbody))]
    public class CoinEntity : MonoBehaviour
    {
        [SerializeField] private int coinValue = 1;
        [SerializeField] private bool isHighValue;

        private Rigidbody _rb;
        private CoinPhysicsConfig _config;
        private float _spawnTime;
        private bool _usingContinuous;
        private readonly Dictionary<int, float> _chuckerCooldowns = new Dictionary<int, float>(4);

        public Rigidbody Body => _rb;
        public int Value => coinValue;
        public bool IsHighValue => isHighValue;
        public bool IsActiveInField { get; private set; }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
        }

        public void ConfigureMetadata(int value, bool highValue)
        {
            coinValue = Mathf.Max(1, value);
            isHighValue = highValue;
        }

        public void Activate(
            Vector3 position,
            Quaternion rotation,
            Vector3 initialVelocity,
            Vector3 initialAngularVelocity,
            CoinPhysicsConfig config,
            bool startContinuous = true)
        {
            _config = config;
            _spawnTime = Time.time;
            _chuckerCooldowns.Clear();
            IsActiveInField = true;

            transform.SetPositionAndRotation(position, rotation);
            gameObject.SetActive(true);

            _rb.isKinematic = false;
            _rb.collisionDetectionMode = startContinuous
                ? CollisionDetectionMode.ContinuousDynamic
                : CollisionDetectionMode.Discrete;
            _usingContinuous = startContinuous;

            _rb.linearVelocity = initialVelocity;
            _rb.angularVelocity = initialAngularVelocity;
        }

        public void Deactivate()
        {
            IsActiveInField = false;
            _usingContinuous = false;
            _chuckerCooldowns.Clear();

            if (_rb != null)
            {
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
                _rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
            }

            gameObject.SetActive(false);
        }

        private void FixedUpdate()
        {
            if (!_usingContinuous || _config == null) return;

            if (Time.time - _spawnTime < _config.continuousGraceDuration) return;

            float speedSqr = _rb.linearVelocity.sqrMagnitude;
            float threshold = _config.fastSpeedThreshold;
            if (speedSqr < threshold * threshold)
            {
                _rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
                _usingContinuous = false;
            }
        }

        public bool TryMarkChuckerPassed(int gateId, float cooldownSeconds = 1.5f)
        {
            float now = Time.time;
            if (_chuckerCooldowns.TryGetValue(gateId, out float nextAllowedTime) && now < nextAllowedTime)
            {
                return false;
            }

            _chuckerCooldowns[gateId] = now + cooldownSeconds;
            return true;
        }
    }
}
