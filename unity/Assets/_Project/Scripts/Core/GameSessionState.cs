using System;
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

        public int PlayerCoins { get; private set; }
        public float ProgressiveJp { get; private set; }
        public int LotteryStock { get; private set; }
        public int MaxLotteryStock => maxLotteryStock;
        public int TotalInsertedCoins { get; private set; }
        public int TotalWonCoins { get; private set; }
        public int TotalChuckerHits { get; private set; }

        public event Action OnStateChanged;
        public event Action<int> OnLotteryStockAdded;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            PlayerCoins = initialPlayerCoins;
            ProgressiveJp = initialProgressiveJp;
            LotteryStock = 0;
        }

        public bool TryConsumeInsertCoin(int cost = 1)
        {
            if (PlayerCoins < cost)
            {
                return false;
            }

            PlayerCoins -= cost;
            TotalInsertedCoins += cost;
            ProgressiveJp += jpIncrementPerInsert * cost;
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

        public bool AddLotteryStock(int amount = 1)
        {
            if (amount <= 0) return false;

            TotalChuckerHits += amount;
            int prev = LotteryStock;
            LotteryStock = Mathf.Min(maxLotteryStock, LotteryStock + amount);
            OnStateChanged?.Invoke();

            if (LotteryStock > prev)
            {
                OnLotteryStockAdded?.Invoke(LotteryStock);
                return true;
            }

            return false;
        }

        public bool TryConsumeLotteryStock()
        {
            if (LotteryStock <= 0) return false;

            LotteryStock--;
            OnStateChanged?.Invoke();
            return true;
        }
    }
}
