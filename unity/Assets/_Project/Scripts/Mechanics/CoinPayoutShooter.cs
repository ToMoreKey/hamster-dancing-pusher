using HamsterPusher.Config;
using HamsterPusher.UI;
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
        [SerializeField] private float chuteWidth = 2.4f;

        private int _pendingNormalCoins;
        private int _pendingHighValueCoins;
        private float _accumulator;

        public int PendingTotalCoins => _pendingNormalCoins + _pendingHighValueCoins;

        public void EnqueuePayout(int totalCoinValue)
        {
            if (totalCoinValue <= 0) return;
            _pendingNormalCoins += totalCoinValue;
            GameplayJuiceManager.Instance?.AddPayoutCountup(totalCoinValue);
        }

        public void EnqueueHighValuePayout(int highValueCoinCount)
        {
            if (highValueCoinCount <= 0) return;
            _pendingHighValueCoins += highValueCoinCount;
            int valueEach = config != null ? config.highValueCoinMultiplier : 10;
            GameplayJuiceManager.Instance?.AddPayoutCountup(highValueCoinCount * valueEach);
        }

        private void Update()
        {
            if (PendingTotalCoins <= 0 || coinPool == null || config == null) return;

            // 大量払い出し時は「滝のようなジャラジャラ払い出し」バーストモードへ自動加速
            bool waterfallBurst = PendingTotalCoins >= 25;
            float rate = Mathf.Max(1f, config.payoutCoinsPerSecond) * (waterfallBurst ? 2.1f : 1.0f);
            _accumulator += Time.deltaTime * rate;

            while (_accumulator >= 1f && PendingTotalCoins > 0)
            {
                _accumulator -= 1f;
                if (_pendingHighValueCoins > 0)
                {
                    _pendingHighValueCoins--;
                    ShootOne(isHighValue: true, waterfallBurst);
                }
                else if (_pendingNormalCoins > 0)
                {
                    _pendingNormalCoins--;
                    ShootOne(isHighValue: false, waterfallBurst);
                }
            }

            if (PendingTotalCoins == 0)
            {
                _accumulator = 0f;
            }
        }

        private void ShootOne(bool isHighValue, bool waterfallBurst)
        {
            Transform origin = chuteOrigin != null ? chuteOrigin : transform;
            float sideBias = waterfallBurst
                ? (Random.value < 0.5f ? -chuteWidth * 0.34f : chuteWidth * 0.34f) + Random.Range(-0.35f, 0.35f)
                : Random.Range(-chuteWidth * 0.5f, chuteWidth * 0.5f);

            Vector3 spawnPos = origin.position + new Vector3(
                sideBias,
                Random.Range(-0.08f, 0.14f),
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
