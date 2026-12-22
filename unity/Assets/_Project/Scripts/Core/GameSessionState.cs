using System;
using System.Collections.Generic;
using HamsterPusher.Lottery;
using UnityEngine;

namespace HamsterPusher.Core
{
    public class GameSessionState : MonoBehaviour
    {
        [Header("Initial Values")]
        [SerializeField] private int initialPlayerCoins = 200;
        [SerializeField] private float initialProgressiveJp = 500f;
        [SerializeField] private float jpIncrementPerInsert = 0.5f;
        [SerializeField] private int maxLotteryStock = 10;

        private readonly List<LotteryTicket> _reserveQueue = new List<LotteryTicket>(16);
        private CageShopManager _cachedShop;

        public int PlayerCoins { get; private set; }
        public float ProgressiveJp { get; private set; }
        public int LotteryStock => _reserveQueue.Count;
        public int MaxLotteryStock => maxLotteryStock;
        public IReadOnlyList<LotteryTicket> ReserveQueue => _reserveQueue;
        public int TotalInsertedCoins { get; private set; }
        public int TotalWonCoins { get; private set; }
        public int TotalChuckerHits { get; private set; }
        public int TotalDancesCompleted { get; private set; }
        public int TotalJpcTriggered { get; private set; }
        public int BestRushStreak { get; private set; }
        public int CollectedBalls { get; private set; }

        public event Action OnStateChanged;
        public event Action<LotteryTicket> OnTicketEnqueued;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            PlayerCoins = initialPlayerCoins;
            ProgressiveJp = initialProgressiveJp;
            _reserveQueue.Clear();
        }

        public bool TryConsumeInsertCoin(int cost = 1)
        {
            if (PlayerCoins < cost)
            {
                return false;
            }

            PlayerCoins -= cost;
            TotalInsertedCoins += cost;
            if (_cachedShop == null) _cachedShop = FindFirstObjectByType<CageShopManager>();
            float jpMult = _cachedShop != null ? _cachedShop.JpIncrementMultiplier : 1f;
            ProgressiveJp += jpIncrementPerInsert * jpMult * cost;
            OnStateChanged?.Invoke();
            return true;
        }

        public bool TrySpendCoins(int cost)
        {
            if (cost <= 0) return true;
            if (PlayerCoins < cost) return false;

            PlayerCoins -= cost;
            OnStateChanged?.Invoke();
            return true;
        }

        public void AddWonCoins(int amount)
        {
            if (amount <= 0) return;

            PlayerCoins += amount;
            TotalWonCoins += amount;
            OnStateChanged?.Invoke();
        }

        public void AddDebugCoins(int amount)
        {
            if (amount <= 0) return;

            PlayerCoins += amount;
            OnStateChanged?.Invoke();
        }

        public bool TryEnqueueLotteryTicket(LotteryTicket ticket, bool countAsChuckerHit = true)
        {
            if (countAsChuckerHit)
            {
                TotalChuckerHits++;
            }

            if (_reserveQueue.Count >= maxLotteryStock)
            {
                OnStateChanged?.Invoke();
                return false;
            }

            _reserveQueue.Add(ticket);
            OnStateChanged?.Invoke();
            OnTicketEnqueued?.Invoke(ticket);
            return true;
        }

        public bool TryDequeueLotteryTicket(out LotteryTicket ticket)
        {
            if (_reserveQueue.Count == 0)
            {
                ticket = default;
                return false;
            }

            ticket = _reserveQueue[0];
            _reserveQueue.RemoveAt(0);
            OnStateChanged?.Invoke();
            return true;
        }

        public void NotifyDanceCompleted()
        {
            TotalDancesCompleted++;
            OnStateChanged?.Invoke();
        }

        public void NotifyJpcTriggered()
        {
            TotalJpcTriggered++;
            OnStateChanged?.Invoke();
        }

        public void RecordRushStreak(int streak)
        {
            if (streak > BestRushStreak)
            {
                BestRushStreak = streak;
                OnStateChanged?.Invoke();
            }
        }

        public int ConsumeProgressiveJp()
        {
            int awarded = Mathf.Max(0, Mathf.FloorToInt(ProgressiveJp));
            ProgressiveJp = initialProgressiveJp;
            OnStateChanged?.Invoke();
            return awarded;
        }

        public int AddCollectedBall(int amount = 1)
        {
            if (amount <= 0) return CollectedBalls;
            CollectedBalls += amount;
            OnStateChanged?.Invoke();
            return CollectedBalls;
        }

        public void ResetCollectedBalls()
        {
            CollectedBalls = 0;
            OnStateChanged?.Invoke();
        }

        public void ApplyLoadedState(
            int coins,
            float progressiveJp,
            int totalInserted,
            int totalWon,
            int totalChuckerHits,
            int totalDances,
            int totalJpc,
            int bestRushStreak,
            int collectedBalls = 0)
        {
            PlayerCoins = Mathf.Max(0, coins);
            ProgressiveJp = Mathf.Max(initialProgressiveJp, progressiveJp);
            TotalInsertedCoins = Mathf.Max(0, totalInserted);
            TotalWonCoins = Mathf.Max(0, totalWon);
            TotalChuckerHits = Mathf.Max(0, totalChuckerHits);
            TotalDancesCompleted = Mathf.Max(0, totalDances);
            TotalJpcTriggered = Mathf.Max(0, totalJpc);
            BestRushStreak = Mathf.Max(0, bestRushStreak);
            CollectedBalls = Mathf.Max(0, collectedBalls);
            OnStateChanged?.Invoke();
        }

        public void ResetToDefaults()
        {
            PlayerCoins = initialPlayerCoins;
            ProgressiveJp = initialProgressiveJp;
            TotalInsertedCoins = 0;
            TotalWonCoins = 0;
            TotalChuckerHits = 0;
            TotalDancesCompleted = 0;
            TotalJpcTriggered = 0;
            BestRushStreak = 0;
            CollectedBalls = 0;
            _reserveQueue.Clear();
            OnStateChanged?.Invoke();
        }
    }
}
