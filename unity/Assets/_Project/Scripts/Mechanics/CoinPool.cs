using System.Collections.Generic;
using HamsterPusher.Config;
using UnityEngine;

namespace HamsterPusher.Mechanics
{
    public class CoinPool : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private CoinPhysicsConfig config;
        [SerializeField] private CoinEntity normalCoinPrefab;
        [SerializeField] private CoinEntity highValueCoinPrefab;
        [SerializeField] private Transform poolContainer;

        [Header("Initial Field Seed (M1 Prototype)")]
        [SerializeField] private bool seedOnStart = true;
        [SerializeField] private int initialUpperCoins = 45;
        [SerializeField] private int initialMiddleCoins = 75;
        [SerializeField] private int initialLowerCoins = 110;
        [SerializeField] private Bounds upperSeedBounds = new Bounds(new Vector3(0f, 0.85f, 2.15f), new Vector3(3.6f, 0.22f, 0.6f));
        [SerializeField] private Bounds middleSeedBounds = new Bounds(new Vector3(0f, 0.50f, 0.45f), new Vector3(3.6f, 0.22f, 1.3f));
        [SerializeField] private Bounds lowerSeedBounds = new Bounds(new Vector3(0f, 0.18f, -1.75f), new Vector3(3.8f, 0.22f, 1.1f));

        private readonly Queue<CoinEntity> _normalPool = new Queue<CoinEntity>(384);
        private readonly Queue<CoinEntity> _highValuePool = new Queue<CoinEntity>(64);
        private readonly List<CoinEntity> _activeCoins = new List<CoinEntity>(400);

        public CoinPhysicsConfig Config => config;
        public IReadOnlyList<CoinEntity> ActiveCoins => _activeCoins;
        public int ActiveCoinCount => _activeCoins.Count;

        public int ActiveNormalCoinCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _activeCoins.Count; i++)
                {
                    if (!_activeCoins[i].IsHighValue) count++;
                }
                return count;
            }
        }

        public int SleepingCoinCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _activeCoins.Count; i++)
                {
                    if (_activeCoins[i].Body != null && _activeCoins[i].Body.IsSleeping())
                    {
                        count++;
                    }
                }
                return count;
            }
        }

        private void Awake()
        {
            if (poolContainer == null)
            {
                poolContainer = transform;
            }

            Prewarm();
        }

        private void Start()
        {
            if (seedOnStart)
            {
                SeedFieldCoins(upperSeedBounds, initialUpperCoins);
                SeedFieldCoins(middleSeedBounds, initialMiddleCoins);
                SeedFieldCoins(lowerSeedBounds, initialLowerCoins);
            }
        }

        private void Prewarm()
        {
            int normalCount = config != null ? config.initialNormalPoolSize : 350;
            int highCount = config != null ? config.initialHighValuePoolSize : 60;

            if (normalCoinPrefab != null)
            {
                for (int i = 0; i < normalCount; i++)
                {
                    var coin = CreateInstance(normalCoinPrefab, false);
                    _normalPool.Enqueue(coin);
                }
            }

            if (highValueCoinPrefab != null)
            {
                for (int i = 0; i < highCount; i++)
                {
                    var coin = CreateInstance(highValueCoinPrefab, true);
                    _highValuePool.Enqueue(coin);
                }
            }
        }

        private CoinEntity CreateInstance(CoinEntity prefab, bool isHighValue)
        {
            var coin = Instantiate(prefab, poolContainer);
            int value = config != null
                ? (isHighValue ? config.highValueCoinValue : config.normalCoinValue)
                : (isHighValue ? 10 : 1);
            coin.ConfigureMetadata(value, isHighValue);
            coin.Deactivate();
            return coin;
        }

        public CoinEntity SpawnCoin(
            Vector3 position,
            Quaternion rotation,
            Vector3 velocity,
            Vector3 angularVelocity,
            bool isHighValue = false,
            bool startContinuous = true)
        {
            var queue = isHighValue ? _highValuePool : _normalPool;
            var prefab = isHighValue ? highValueCoinPrefab : normalCoinPrefab;

            if (prefab == null) return null;

            CoinEntity coin = queue.Count > 0 ? queue.Dequeue() : CreateInstance(prefab, isHighValue);
            coin.Activate(position, rotation, velocity, angularVelocity, config, startContinuous);
            _activeCoins.Add(coin);
            return coin;
        }

        public void ReturnCoin(CoinEntity coin)
        {
            if (coin == null || !coin.IsActiveInField) return;

            coin.Deactivate();
            _activeCoins.Remove(coin);

            if (coin.IsHighValue)
            {
                _highValuePool.Enqueue(coin);
            }
            else
            {
                _normalPool.Enqueue(coin);
            }
        }

        public void SeedFieldCoins(Bounds bounds, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 pos = new Vector3(
                    Random.Range(bounds.min.x, bounds.max.x),
                    Random.Range(bounds.min.y, bounds.max.y),
                    Random.Range(bounds.min.z, bounds.max.z)
                );
                Quaternion rot = Quaternion.Euler(
                    Random.Range(-4f, 4f),
                    Random.Range(0f, 360f),
                    Random.Range(-4f, 4f)
                );
                SpawnCoin(pos, rot, Vector3.zero, Vector3.zero, false, startContinuous: false);
            }
        }
    }
}
