using System;
using System.Collections.Generic;
using System.IO;
using HamsterPusher.Audio;
using HamsterPusher.UI;
using UnityEngine;

namespace HamsterPusher.Core
{
    [Serializable]
    public class GameSaveData
    {
        public int version = 2;
        public int playerCoins = 200;
        public float progressiveJp = 500f;
        public int totalInsertedCoins;
        public int totalWonCoins;
        public int totalChuckerHits;
        public int totalDancesCompleted;
        public int totalJpcTriggered;
        public int bestRushStreak;
        public int collectedBalls;
        public long lastSavedUtcTicks;
        public bool isMuted;
        public bool isBgmMuted;
        public bool vibrationEnabled = true;
        public bool coinReflectionEnabled = true;
        public bool useIllustrationHamster;
        public List<string> ownedShopItemIds = new List<string>();
        public string equippedLeftItemId = CageShopManager.DefaultLeftId;
        public string equippedRightItemId = CageShopManager.DefaultRightId;
        public string equippedThemeId = CageShopManager.DefaultThemeId;
        public List<string> claimedMissionIds = new List<string>();
        public List<string> unlockedGalleryIds = new List<string>();
        public string lastLoginDateYmd;
        public int loginStreakDays;
    }

    public class SaveDataManager : MonoBehaviour
    {
        [SerializeField] private GameSessionState sessionState;
        [SerializeField] private ProceduralAudioManager audioManager;
        [SerializeField] private VisualSettingsManager visualSettingsManager;
        [SerializeField] private CageShopManager cageShopManager;
        [SerializeField] private MissionManager missionManager;
        [SerializeField] private DanceGalleryManager danceGalleryManager;
        [SerializeField] private float autoSaveIntervalSeconds = 10f;

        private string _savePath;
        private float _nextAutoSaveTime;
        private bool _dirty;

        public long LoadedLastSavedUtcTicks { get; private set; }
        public bool HasLoadedSaveFile { get; private set; }
        public int PendingDailyBonusCoins { get; private set; }
        public int CurrentLoginStreak { get; private set; }

        private string _lastLoginDateYmd;
        private int _loginStreakDays;

        public void ConsumeDailyBonusNotice()
        {
            PendingDailyBonusCoins = 0;
        }

        private void Awake()
        {
            _savePath = Path.Combine(Application.persistentDataPath, "hamster_pusher_save.json");
        }

        private void Start()
        {
            Load();
            CheckDailyLoginBonus();
            if (sessionState != null)
            {
                sessionState.OnStateChanged += MarkDirty;
            }
            _nextAutoSaveTime = Time.unscaledTime + autoSaveIntervalSeconds;
        }

        private void CheckDailyLoginBonus()
        {
            if (sessionState == null) return;
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            if (_lastLoginDateYmd == today) return;

            string yesterday = DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd");
            _loginStreakDays = (_lastLoginDateYmd == yesterday) ? (_loginStreakDays + 1) : 1;
            _lastLoginDateYmd = today;

            int bonus = Mathf.Min(500, 150 + _loginStreakDays * 50);
            CurrentLoginStreak = _loginStreakDays;
            PendingDailyBonusCoins = bonus;
            sessionState.AddDebugCoins(bonus);
            Save();
        }

        private void OnDestroy()
        {
            if (sessionState != null)
            {
                sessionState.OnStateChanged -= MarkDirty;
            }
        }

        private void Update()
        {
            if (_dirty && Time.unscaledTime >= _nextAutoSaveTime)
            {
                Save();
                _nextAutoSaveTime = Time.unscaledTime + autoSaveIntervalSeconds;
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                Save();
            }
        }

        private void OnApplicationQuit()
        {
            Save();
        }

        public void MarkDirty()
        {
            _dirty = true;
        }

        public void Load()
        {
            if (string.IsNullOrEmpty(_savePath) || !File.Exists(_savePath))
            {
                HasLoadedSaveFile = false;
                LoadedLastSavedUtcTicks = 0;
                return;
            }

            try
            {
                string json = File.ReadAllText(_savePath);
                var data = JsonUtility.FromJson<GameSaveData>(json);
                if (data == null) return;

                HasLoadedSaveFile = true;
                LoadedLastSavedUtcTicks = data.lastSavedUtcTicks;

                sessionState?.ApplyLoadedState(
                    data.playerCoins,
                    data.progressiveJp,
                    data.totalInsertedCoins,
                    data.totalWonCoins,
                    data.totalChuckerHits,
                    data.totalDancesCompleted,
                    data.totalJpcTriggered,
                    data.bestRushStreak,
                    data.collectedBalls);

                if (audioManager != null)
                {
                    audioManager.SetMuted(data.isMuted);
                    audioManager.SetBgmMuted(data.isBgmMuted);
                }

                if (GameplayJuiceManager.Instance != null)
                {
                    GameplayJuiceManager.Instance.SetVibrationEnabled(data.vibrationEnabled);
                }

                if (visualSettingsManager != null)
                {
                    visualSettingsManager.SetCoinReflectionEnabled(data.coinReflectionEnabled);
                    visualSettingsManager.SetUseIllustrationHamster(data.useIllustrationHamster);
                }

                if (cageShopManager != null)
                {
                    cageShopManager.ApplyLoadedShopState(
                        data.ownedShopItemIds,
                        data.equippedLeftItemId,
                        data.equippedRightItemId,
                        data.equippedThemeId);
                }

                if (missionManager == null) missionManager = FindFirstObjectByType<MissionManager>();
                missionManager?.ApplyLoadedClaimedIds(data.claimedMissionIds);

                if (danceGalleryManager == null) danceGalleryManager = FindFirstObjectByType<DanceGalleryManager>();
                danceGalleryManager?.ApplyLoadedUnlockedIds(data.unlockedGalleryIds);

                _lastLoginDateYmd = data.lastLoginDateYmd;
                _loginStreakDays = Mathf.Max(0, data.loginStreakDays);
                CurrentLoginStreak = _loginStreakDays;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[HamsterPusher] Failed to load save data: {ex.Message}");
            }
        }

        public void Save()
        {
            if (sessionState == null || string.IsNullOrEmpty(_savePath)) return;

            try
            {
                var data = new GameSaveData
                {
                    version = 1,
                    playerCoins = sessionState.PlayerCoins,
                    progressiveJp = sessionState.ProgressiveJp,
                    totalInsertedCoins = sessionState.TotalInsertedCoins,
                    totalWonCoins = sessionState.TotalWonCoins,
                    totalChuckerHits = sessionState.TotalChuckerHits,
                    totalDancesCompleted = sessionState.TotalDancesCompleted,
                    totalJpcTriggered = sessionState.TotalJpcTriggered,
                    bestRushStreak = sessionState.BestRushStreak,
                    collectedBalls = sessionState.CollectedBalls,
                    lastSavedUtcTicks = DateTime.UtcNow.Ticks,
                    isMuted = audioManager != null && audioManager.IsMuted,
                    isBgmMuted = audioManager != null && audioManager.IsBgmMuted,
                    vibrationEnabled = GameplayJuiceManager.Instance == null || GameplayJuiceManager.Instance.VibrationEnabled,
                    coinReflectionEnabled = visualSettingsManager == null || visualSettingsManager.CoinReflectionEnabled,
                    useIllustrationHamster = visualSettingsManager != null && visualSettingsManager.UseIllustrationHamster,
                    ownedShopItemIds = cageShopManager != null ? cageShopManager.ExportOwnedIds() : new List<string>(),
                    equippedLeftItemId = cageShopManager != null ? cageShopManager.EquippedLeftId : CageShopManager.DefaultLeftId,
                    equippedRightItemId = cageShopManager != null ? cageShopManager.EquippedRightId : CageShopManager.DefaultRightId,
                    equippedThemeId = cageShopManager != null ? cageShopManager.EquippedThemeId : CageShopManager.DefaultThemeId,
                    claimedMissionIds = missionManager != null ? missionManager.ExportClaimedIds() : new List<string>(),
                    unlockedGalleryIds = danceGalleryManager != null ? danceGalleryManager.ExportUnlockedIds() : new List<string>(),
                    lastLoginDateYmd = _lastLoginDateYmd,
                    loginStreakDays = _loginStreakDays
                };

                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(_savePath, json);
                _dirty = false;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[HamsterPusher] Failed to save data: {ex.Message}");
            }
        }

        public void ResetSaveData()
        {
            try
            {
                if (!string.IsNullOrEmpty(_savePath) && File.Exists(_savePath))
                {
                    File.Delete(_savePath);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[HamsterPusher] Failed to delete save file: {ex.Message}");
            }

            HasLoadedSaveFile = false;
            LoadedLastSavedUtcTicks = 0;
            sessionState?.ResetToDefaults();
            cageShopManager?.ResetToDefaults();
            missionManager?.ResetToDefaults();
            danceGalleryManager?.ResetToDefaults();
            Save();
        }
    }
}
