using System.Collections.Generic;
using HamsterPusher.Audio;
using HamsterPusher.UI;
using UnityEngine;

namespace HamsterPusher.Core
{
    public enum MissionMetric
    {
        TotalInsertedCoins,
        TotalWonCoins,
        TotalDancesCompleted,
        TotalJpcTriggered,
        BestRushStreak,
        ShopPurchasedCount,
        HamsterRank
    }

    public readonly struct MissionDefinition
    {
        public readonly string Id;
        public readonly string Title;
        public readonly MissionMetric Metric;
        public readonly int Target;
        public readonly int RewardCoins;

        public MissionDefinition(string id, string title, MissionMetric metric, int target, int rewardCoins)
        {
            Id = id;
            Title = title;
            Metric = metric;
            Target = target;
            RewardCoins = rewardCoins;
        }
    }

    /// <summary>
    /// 累計プレイ実績に応じて報酬コインを受け取れるミッション＆実績マネージャー。
    /// </summary>
    public class MissionManager : MonoBehaviour
    {
        [SerializeField] private GameSessionState sessionState;
        [SerializeField] private SaveDataManager saveDataManager;
        [SerializeField] private ProceduralAudioManager audioManager;

        private static readonly MissionDefinition[] Definitions =
        {
            new MissionDefinition("ins_50",   "コインを50枚投入しよう",           MissionMetric.TotalInsertedCoins,    50,   50),
            new MissionDefinition("ins_300",  "コインを300枚投入しよう",          MissionMetric.TotalInsertedCoins,   300,  150),
            new MissionDefinition("ins_1000", "コインを1,000枚投入しよう",        MissionMetric.TotalInsertedCoins,  1000,  400),
            new MissionDefinition("win_100",  "コインを100枚獲得しよう",          MissionMetric.TotalWonCoins,        100,   80),
            new MissionDefinition("win_500",  "コインを500枚獲得しよう",          MissionMetric.TotalWonCoins,        500,  250),
            new MissionDefinition("win_1500", "コインを1,500枚獲得しよう",        MissionMetric.TotalWonCoins,       1500,  600),
            new MissionDefinition("win_5000", "コインを5,000枚獲得しよう",        MissionMetric.TotalWonCoins,       5000, 1500),
            new MissionDefinition("dan_10",   "ハムダンスを10回見よう",           MissionMetric.TotalDancesCompleted,  10,  100),
            new MissionDefinition("dan_50",   "ハムダンスを50回見よう",           MissionMetric.TotalDancesCompleted,  50,  300),
            new MissionDefinition("dan_100",  "ハムダンスを100回見よう",          MissionMetric.TotalDancesCompleted, 100,  700),
            new MissionDefinition("jpc_1",    "収穫ラッシュに1回突入しよう",      MissionMetric.TotalJpcTriggered,      1,  150),
            new MissionDefinition("jpc_5",    "収穫ラッシュに5回突入しよう",      MissionMetric.TotalJpcTriggered,      5,  500),
            new MissionDefinition("rush_5",   "収穫ラッシュで5連達成しよう",      MissionMetric.BestRushStreak,         5,  500),
            new MissionDefinition("rush_10",  "収穫ラッシュで10連達成しよう",     MissionMetric.BestRushStreak,        10, 1200),
            new MissionDefinition("shop_3",   "ショップで3個購入しよう",          MissionMetric.ShopPurchasedCount,     3,  350),
            new MissionDefinition("shop_10",  "ショップで10個購入しよう",         MissionMetric.ShopPurchasedCount,    10, 1500),
            new MissionDefinition("rank_5",   "なかよしランクLv.5に到達しよう",   MissionMetric.HamsterRank,            5,  400),
            new MissionDefinition("rank_10",  "伝説のハム王(Lv.10)に到達しよう",  MissionMetric.HamsterRank,           10, 2000),
        };

        private CageShopManager _cachedShop;

        private readonly HashSet<string> _claimedIds = new HashSet<string>();
        private readonly HashSet<string> _notifiedIds = new HashSet<string>();

        public IReadOnlyList<MissionDefinition> Missions => Definitions;

        private void Start()
        {
            if (sessionState != null)
            {
                sessionState.OnStateChanged += CheckNewlyCompleted;
            }
            // 起動時にすでに達成済みのものは通知済み扱いにして初回スパムを防ぐ
            for (int i = 0; i < Definitions.Length; i++)
            {
                if (IsCompleted(Definitions[i]))
                {
                    _notifiedIds.Add(Definitions[i].Id);
                }
            }
        }

        private void OnDestroy()
        {
            if (sessionState != null)
            {
                sessionState.OnStateChanged -= CheckNewlyCompleted;
            }
        }

        public int GetCurrentValue(MissionMetric metric)
        {
            if (sessionState == null) return 0;
            if (metric == MissionMetric.ShopPurchasedCount)
            {
                if (_cachedShop == null) _cachedShop = FindFirstObjectByType<CageShopManager>();
                return _cachedShop != null ? _cachedShop.PurchasedItemCount : 0;
            }
            return metric switch
            {
                MissionMetric.TotalInsertedCoins => sessionState.TotalInsertedCoins,
                MissionMetric.TotalWonCoins => sessionState.TotalWonCoins,
                MissionMetric.TotalDancesCompleted => sessionState.TotalDancesCompleted,
                MissionMetric.TotalJpcTriggered => sessionState.TotalJpcTriggered,
                MissionMetric.BestRushStreak => sessionState.BestRushStreak,
                MissionMetric.HamsterRank => sessionState.HamsterRank,
                _ => 0
            };
        }

        public bool IsCompleted(MissionDefinition def) => GetCurrentValue(def.Metric) >= def.Target;
        public bool IsClaimed(string id) => _claimedIds.Contains(id);
        public bool IsClaimable(MissionDefinition def) => IsCompleted(def) && !IsClaimed(def.Id);

        public int ClaimableCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < Definitions.Length; i++)
                {
                    if (IsClaimable(Definitions[i])) count++;
                }
                return count;
            }
        }

        public bool TryClaim(string id)
        {
            for (int i = 0; i < Definitions.Length; i++)
            {
                var def = Definitions[i];
                if (def.Id != id) continue;
                if (!IsClaimable(def)) return false;

                _claimedIds.Add(def.Id);
                sessionState?.AddDebugCoins(def.RewardCoins);
                audioManager?.PlayMissionComplete();
                GameplayJuiceManager.Instance?.ShowBanner($"ミッション報酬 +{def.RewardCoins}枚！", def.Title, BannerTheme.Mission, 2.0f);
                saveDataManager?.Save();
                return true;
            }
            return false;
        }

        public List<string> ExportClaimedIds() => new List<string>(_claimedIds);

        public void ApplyLoadedClaimedIds(List<string> ids)
        {
            _claimedIds.Clear();
            if (ids != null)
            {
                for (int i = 0; i < ids.Count; i++)
                {
                    if (!string.IsNullOrEmpty(ids[i])) _claimedIds.Add(ids[i]);
                }
            }
            // 読み込み済み達成項目は再通知しない
            for (int i = 0; i < Definitions.Length; i++)
            {
                if (IsCompleted(Definitions[i])) _notifiedIds.Add(Definitions[i].Id);
            }
        }

        public void ResetToDefaults()
        {
            _claimedIds.Clear();
            _notifiedIds.Clear();
        }

        private void CheckNewlyCompleted()
        {
            if (TitleScreenController.IsTitleScreenOpen) return;
            for (int i = 0; i < Definitions.Length; i++)
            {
                var def = Definitions[i];
                if (IsClaimable(def) && !_notifiedIds.Contains(def.Id))
                {
                    _notifiedIds.Add(def.Id);
                    audioManager?.PlayMissionComplete();
                    GameplayJuiceManager.Instance?.ShowBanner("★ ミッション達成！ ★", $"{def.Title}（ミッション画面で受取）", BannerTheme.Mission, 2.2f);
                }
            }
        }
    }
}
