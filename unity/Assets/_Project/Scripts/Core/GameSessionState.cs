using System;
using System.Collections.Generic;
using HamsterPusher.Audio;
using HamsterPusher.Lottery;
using HamsterPusher.UI;
using UnityEngine;

namespace HamsterPusher.Core
{
    public class GameSessionState : MonoBehaviour
    {
        [Header("Initial Values")]
        [SerializeField] private int initialPlayerCoins = 200;
        [SerializeField] private float initialProgressiveJp = 500f;
        [SerializeField] private float jpIncrementPerInsert = 0.5f;
        [SerializeField] private int maxLotteryStock = 5;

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

        // ひまわりフィーバータイム（35枚獲得ごとに30秒間確変！）
        public const float FeverDurationSeconds = 30f;
        private const int CoinsPerFever = 35;
        private int _feverCoinAccum;
        private ProceduralAudioManager _cachedAudio;

        public float FeverTimeRemaining { get; private set; }
        public bool IsFeverActive => FeverTimeRemaining > 0f;
        public float FeverGaugeProgress01 => IsFeverActive
            ? Mathf.Clamp01(FeverTimeRemaining / FeverDurationSeconds)
            : Mathf.Clamp01(_feverCoinAccum / (float)CoinsPerFever);

        private void Update()
        {
            if (FeverTimeRemaining > 0f)
            {
                FeverTimeRemaining = Mathf.Max(0f, FeverTimeRemaining - Time.deltaTime);
            }
        }

        public void TriggerFeverTime(float duration = FeverDurationSeconds)
        {
            bool wasActive = IsFeverActive;
            FeverTimeRemaining = Mathf.Max(FeverTimeRemaining, duration);
            _feverCoinAccum = 0;
            if (!wasActive)
            {
                if (_cachedAudio == null) _cachedAudio = FindFirstObjectByType<ProceduralAudioManager>();
                _cachedAudio?.PlayJpcStart();
                GameplayJuiceManager.Instance?.ShowBanner("★ ひまわりフィーバー突入！！ ★", "30秒間 当たり期待度＆ボール出現UP！！", BannerTheme.Jpc, 2.3f);
            }
            OnStateChanged?.Invoke();
        }

        // なかよし度（ハムスターランク Lv.1〜10）
        private static readonly int[] RankExpThresholds = { 0, 120, 320, 650, 1150, 1850, 2800, 4100, 5800, 8000 };
        private static readonly string[] RankTitles =
        {
            "見習いハム", "もぐもぐハム", "元気ダンサー", "リズムハム", "ひまわりスター",
            "キラキラハム", "フィーバーハム", "ゴールデンハム", "伝説のダンサー", "伝説のハム王"
        };

        public int HamsterExp => TotalInsertedCoins + TotalWonCoins + TotalDancesCompleted * 15;

        public int HamsterRank
        {
            get
            {
                int exp = HamsterExp;
                int rank = 1;
                for (int i = 1; i < RankExpThresholds.Length; i++)
                {
                    if (exp >= RankExpThresholds[i]) rank = i + 1;
                }
                return rank;
            }
        }

        public string HamsterRankTitle => RankTitles[Mathf.Clamp(HamsterRank - 1, 0, RankTitles.Length - 1)];

        public float HamsterRankProgress01
        {
            get
            {
                int r = HamsterRank;
                if (r >= RankExpThresholds.Length) return 1f;
                int prev = RankExpThresholds[r - 1];
                int next = RankExpThresholds[r];
                return Mathf.Clamp01((HamsterExp - prev) / (float)Mathf.Max(1, next - prev));
            }
        }

        public int RankRecoverCapBonus => (HamsterRank - 1) * 10;
        public float RankJpBaseBonus => (HamsterRank - 1) * 25f;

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

            if (!IsFeverActive && !TitleScreenController.IsTitleScreenOpen)
            {
                _feverCoinAccum += amount;
                if (_feverCoinAccum >= CoinsPerFever)
                {
                    TriggerFeverTime();
                }
            }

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
            ProgressiveJp = initialProgressiveJp + RankJpBaseBonus;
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
