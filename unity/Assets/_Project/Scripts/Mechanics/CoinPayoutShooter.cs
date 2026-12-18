using HamsterPusher.Config;
using UnityEngine;

namespace HamsterPusher.Mechanics
{
    public class CoinPayoutShooter : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private CoinPhysicsConfig config;
        [SerializeField] private CoinPool coinPool;
        [SerializeField] private Transform chuteOrigin;

        [Header("Payout Range")]
        [SerializeField] private float chuteWidth = 3.2f;

        private int _pendingNormalCoins;
        private int _pendingHighValueCoins;
        private float _accumulator;

        public int PendingTotalCoins => _pendingNormalCoins + _pendingHighValueCoins;

        public void EnqueuePayout(int totalCoinValue)
        {
            if (totalCoinValue <= 0) return;
            _pendingNormalCoins += totalCoinValue;
        }

        public void EnqueueHighValuePayout(int highValueCoinCount)
        {
            if (highValueCoinCount <= 0) return;
            _pendingHighValueCoins += highValueCoinCount;
        }

        private void Update()
        {
            if (PendingTotalCoins <= 0 || coinPool == null || config == null) return;

            float rate = Mathf.Max(1f, config.payoutCoinsPerSecond);
            _accumulator += Time.deltaTime * rate;

            while (_accumulator >= 1f && PendingTotalCoins > 0)
            {
                _accumulator -= 1f;
                if (_pendingHighValueCoins > 0)
                {
                    _pendingHighValueCoins--;
                    ShootOne(isHighValue: true);
                }
                else if (_pendingNormalCoins > 0)
                {
                    _pendingNormalCoins--;
                    ShootOne(isHighValue: false);
                }
            }

            if (PendingTotalCoins == 0)
            {
                _accumulator = 0f;
            }
        }

        private void ShootOne(bool isHighValue)
        {
            Transform origin = chuteOrigin != null ? chuteOrigin : transform;
            Vector3 spawnPos = origin.position + new Vector3(
                Random.Range(-chuteWidth * 0.5f, chuteWidth * 0.5f),
                Random.Range(-0.08f, 0.12f),
                Random.Range(-0.15f, 0.15f)
            );

            Quaternion rot = Quaternion.Euler(
                Random.Range(45f, 80f),
                Random.Range(0f, 360f),
                Random.Range(-15f, 15f)
            );

            Vector3 vel = config.payoutBaseVelocity + new Vector3(
                Random.Range(-config.payoutSpreadX, config.payoutSpreadX),
                Random.Range(-0.3f, 0.3f),
                Random.Range(-0.5f, 0.4f)
            );

            Vector3 angVel = Random.insideUnitSphere * 3.5f;
            coinPool.SpawnCoin(spawnPos, rot, vel, angVel, isHighValue, startContinuous: true);
        }
    }
}
