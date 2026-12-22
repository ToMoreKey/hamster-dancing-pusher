using System;
using UnityEngine;

namespace HamsterPusher.Core
{
    public class CoinRecoveryManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GameSessionState sessionState;
        [SerializeField] private SaveDataManager saveDataManager;

        [Header("Time-Based Recovery")]
        [Tooltip("この枚数未満のとき時間経過で自動回復する")]
        [SerializeField] private int autoRecoverCap = 50;

        [Tooltip("1枚回復するまでの秒数")]
        [SerializeField] private float recoverIntervalSeconds = 20f;

        [Header("Rescue / Rewarded Ad Bonus")]
        [SerializeField] private int rescueBonusCoins = 100;
        [SerializeField] private float rescueCooldownSeconds = 30f;

        private IRewardedAdProvider _adProvider = new MockRewardedAdProvider();
        private float _recoverTimer;
        private float _nextRescueAllowedTime;

        public int AutoRecoverCap => autoRecoverCap + (sessionState != null ? sessionState.RankRecoverCapBonus : 0);
        public int RescueBonusCoins => rescueBonusCoins;
        public float SecondsUntilNextRecover => sessionState != null && sessionState.PlayerCoins < AutoRecoverCap
            ? Mathf.Max(0f, recoverIntervalSeconds - _recoverTimer)
            : 0f;
        public float RescueCooldownRemaining => Mathf.Max(0f, _nextRescueAllowedTime - Time.unscaledTime);
        public bool CanClaimRescue => _adProvider != null && _adProvider.IsReady && RescueCooldownRemaining <= 0f;
        public int LastOfflineRecoveredCoins { get; private set; }

        public void SetRewardedAdProvider(IRewardedAdProvider provider)
        {
            if (provider != null)
            {
                _adProvider = provider;
            }
        }

        private void Start()
        {
            ApplyOfflineRecoveryIfNeeded();
        }

        private void ApplyOfflineRecoveryIfNeeded()
        {
            if (sessionState == null || saveDataManager == null) return;
            if (!saveDataManager.HasLoadedSaveFile || saveDataManager.LoadedLastSavedUtcTicks <= 0) return;
            int cap = AutoRecoverCap;
            if (sessionState.PlayerCoins >= cap) return;

            TimeSpan elapsed = DateTime.UtcNow - new DateTime(saveDataManager.LoadedLastSavedUtcTicks, DateTimeKind.Utc);
            if (elapsed.TotalSeconds < recoverIntervalSeconds) return;

            int recoverable = Mathf.FloorToInt((float)(elapsed.TotalSeconds / recoverIntervalSeconds));
            int need = cap - sessionState.PlayerCoins;
            int grant = Mathf.Clamp(recoverable, 0, need);

            if (grant > 0)
            {
                LastOfflineRecoveredCoins = grant;
                sessionState.AddDebugCoins(grant);
                saveDataManager.MarkDirty();
            }
        }

        private void Update()
        {
            if (sessionState == null) return;

            if (sessionState.PlayerCoins >= AutoRecoverCap)
            {
                _recoverTimer = 0f;
                return;
            }

            _recoverTimer += Time.unscaledDeltaTime;
            if (_recoverTimer >= recoverIntervalSeconds)
            {
                _recoverTimer -= recoverIntervalSeconds;
                sessionState.AddDebugCoins(1);
            }
        }

        public void RequestRescueSupply(Action<bool> onFinished = null)
        {
            if (!CanClaimRescue || sessionState == null)
            {
                onFinished?.Invoke(false);
                return;
            }

            _adProvider.ShowRewardedAd(success =>
            {
                if (success)
                {
                    sessionState.AddDebugCoins(rescueBonusCoins);
                    _nextRescueAllowedTime = Time.unscaledTime + rescueCooldownSeconds;
                    saveDataManager?.Save();
                }
                onFinished?.Invoke(success);
            });
        }
    }
}
