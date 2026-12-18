using System.Collections.Generic;
using HamsterPusher.Config;
using UnityEngine;

namespace HamsterPusher.Mechanics
{
    public class CoinDensityOptimizer : MonoBehaviour
    {
        [SerializeField] private CoinPhysicsConfig config;
        [SerializeField] private CoinPool coinPool;

        private float _nextCheckTime;
        private readonly List<CoinEntity> _candidates = new List<CoinEntity>(32);

        public int TotalMergedBatches { get; private set; }

        private void Update()
        {
            if (config == null || coinPool == null || !config.enableHighValueConversion) return;

            if (Time.time < _nextCheckTime) return;
            _nextCheckTime = Time.time + config.optimizationCheckInterval;

            if (coinPool.ActiveNormalCoinCount <= config.normalCoinThreshold) return;

            TryMergeQuietNormalCoins();
        }

        private void TryMergeQuietNormalCoins()
        {
            int requiredCount = Mathf.Max(2, config.highValueCoinValue / Mathf.Max(1, config.normalCoinValue));
            float maxSpeedSqr = config.mergeMaxSpeed * config.mergeMaxSpeed;

            _candidates.Clear();
            var active = coinPool.ActiveCoins;
            for (int i = 0; i < active.Count; i++)
            {
                var coin = active[i];
                if (coin == null || !coin.IsActiveInField || coin.IsHighValue) continue;
                if (coin.Body == null) continue;

                if (coin.Body.IsSleeping() || coin.Body.linearVelocity.sqrMagnitude <= maxSpeedSqr)
                {
                    _candidates.Add(coin);
                    if (_candidates.Count >= requiredCount)
                    {
                        break;
                    }
                }
            }

            if (_candidates.Count < requiredCount) return;

            Vector3 avgPos = Vector3.zero;
            for (int i = 0; i < _candidates.Count; i++)
            {
                avgPos += _candidates[i].transform.position;
            }
            avgPos /= _candidates.Count;
            avgPos.y += 0.15f;

            for (int i = 0; i < _candidates.Count; i++)
            {
                coinPool.ReturnCoin(_candidates[i]);
            }

            coinPool.SpawnCoin(
                avgPos,
                Quaternion.Euler(0f, Random.Range(0f, 360f), 0f),
                Vector3.zero,
                Vector3.zero,
                isHighValue: true,
                startContinuous: false
            );

            TotalMergedBatches++;
        }
    }
}
