using HamsterPusher.Audio;
using HamsterPusher.Core;
using HamsterPusher.Lottery;
using HamsterPusher.Mechanics;
using UnityEngine;

namespace HamsterPusher.UI
{
    public class PrototypeDebugHud : MonoBehaviour
    {
        [SerializeField] private GameSessionState sessionState;
        [SerializeField] private CoinPool coinPool;
        [SerializeField] private CoinPayoutShooter payoutShooter;
        [SerializeField] private CoinDensityOptimizer densityOptimizer;
        [SerializeField] private DanceLotteryController lotteryController;
        [SerializeField] private JpcRushController jpcRushController;
        [SerializeField] private SaveDataManager saveDataManager;
        [SerializeField] private CoinRecoveryManager recoveryManager;
        [SerializeField] private ProceduralAudioManager audioManager;
        [SerializeField] private VisualSettingsManager visualSettingsManager;

        [Header("Display Mode")]
        [SerializeField] private bool showDebugPanelOnStart = false;

        private static Rect _leftPanelRect;
        private static Rect _rightPanelRect;

        private bool _showDebugPanel;
        private float _fpsTimer;
        private int _fpsFrames;
        private float _currentFps = 60f;

        private GUIStyle _boxStyle;
        private GUIStyle _headerStyle;
        private GUIStyle _labelStyle;
        private GUIStyle _bannerStyle;
        private GUIStyle _rushTitleStyle;
        private GUIStyle _rushSubStyle;
        private GUIStyle _buttonStyle;
        private GUIStyle _seedBadgeStyle;

        private void Awake()
        {
            _showDebugPanel = showDebugPanelOnStart;
        }

        public static bool IsScreenPointOverHud(Vector2 screenPoint)
        {
            Vector2 guiPos = new Vector2(screenPoint.x, Screen.height - screenPoint.y);
            return _leftPanelRect.Contains(guiPos) || _rightPanelRect.Contains(guiPos);
        }

        private void Update()
        {
            _fpsFrames++;
            _fpsTimer += Time.unscaledDeltaTime;
            if (_fpsTimer >= 0.5f)
            {
                _currentFps = _fpsFrames / _fpsTimer;
                _fpsFrames = 0;
                _fpsTimer = 0f;
            }
        }

        private void EnsureStyles()
        {
            if (_boxStyle != null) return;

            float scale = Mathf.Clamp(Screen.height / 720f, 0.85f, 2.0f);
            int fontSize = Mathf.RoundToInt(17f * scale);

            _boxStyle = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(12, 12, 10, 10)
            };

            _headerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(19f * scale),
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(1f, 0.9f, 0.35f) }
            };

            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = fontSize,
                normal = { textColor = Color.white }
            };

            _bannerStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = Mathf.RoundToInt(16f * scale),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
                normal = { textColor = new Color(1f, 0.95f, 0.55f) }
            };

            _rushTitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(24f * scale),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(1f, 0.92f, 0.25f) }
            };

            _rushSubStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(17f * scale),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white }
            };

            _buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = Mathf.RoundToInt(15f * scale),
                fontStyle = FontStyle.Bold
            };

            _seedBadgeStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = Mathf.RoundToInt(14f * scale),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
        }

        private void OnGUI()
        {
            EnsureStyles();

            float margin = 16f;
            float panelW = Mathf.Clamp(Screen.width * 0.24f, 260f, 380f);
            float leftH = _showDebugPanel
                ? Mathf.Clamp(Screen.height * 0.66f, 390f, 540f)
                : Mathf.Clamp(Screen.height * 0.30f, 185f, 240f);
            float rightH = _showDebugPanel
                ? Mathf.Clamp(Screen.height * 0.84f, 500f, 650f)
                : Mathf.Clamp(Screen.height * 0.39f, 240f, 305f);

            _leftPanelRect = new Rect(margin, margin, panelW, leftH);
            _rightPanelRect = new Rect(Screen.width - panelW - margin, margin, panelW, rightH);

            DrawLeftPanel(_leftPanelRect);
            DrawRightPanel(_rightPanelRect);

            if (jpcRushController != null && jpcRushController.IsRushActive)
            {
                DrawJpcRushBanner();
            }

            float guideW = Mathf.Min(Screen.width * 0.52f, 640f);
            float guideH = 36f;
            Rect guideRect = new Rect((Screen.width - guideW) * 0.5f, Screen.height - guideH - 12f, guideW, guideH);
            GUI.Box(guideRect, "画面中央をタップ/長押しでコイン投入・左右スワイプで照準 (PC: Space連射)", _boxStyle);
        }

        private void DrawLeftPanel(Rect rect)
        {
            GUILayout.BeginArea(rect, _boxStyle);
            GUILayout.Label("HAMSTER DANCING", _headerStyle);
            GUILayout.Space(4);

            if (sessionState != null)
            {
                GUILayout.Label($"JP: {Mathf.FloorToInt(sessionState.ProgressiveJp):N0}  (BEST: {sessionState.BestRushStreak}連)", _labelStyle);
                GUILayout.Label($"STOCK: {sessionState.LotteryStock} / {sessionState.MaxLotteryStock}", _labelStyle);
                GUILayout.Space(4);
                DrawReserveSeedRow();
            }

            GUILayout.Space(6);
            if (lotteryController != null)
            {
                GUILayout.Box(lotteryController.LastResultBanner, _bannerStyle, GUILayout.Height(44));

                if (_showDebugPanel)
                {
                    GUILayout.Space(8);
                    GUILayout.Label("DEBUG: DANCE & JPC", _headerStyle);
                    if (GUILayout.Button("+1 Random Dance Stock", _buttonStyle, GUILayout.Height(30)))
                    {
                        lotteryController.EnqueueRandomDebugTicket();
                    }

                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("Medium (+40)", _buttonStyle, GUILayout.Height(30)))
                    {
                        lotteryController.EnqueueDebugTicket(DanceOutcomeType.MediumWin);
                    }
                    if (GUILayout.Button("Big (+100)", _buttonStyle, GUILayout.Height(30)))
                    {
                        lotteryController.EnqueueDebugTicket(DanceOutcomeType.BigWin);
                    }
                    GUILayout.EndHorizontal();

                    if (GUILayout.Button("Force JPC (収穫ラッシュ)", _buttonStyle, GUILayout.Height(30)))
                    {
                        lotteryController.EnqueueDebugTicket(DanceOutcomeType.JpcTrigger);
                    }

                    if (jpcRushController != null)
                    {
                        if (GUILayout.Button("Start JPC + 次回おかわり確定", _buttonStyle, GUILayout.Height(30)))
                        {
                            jpcRushController.ArmGuaranteedRevivalForTest();
                            if (!jpcRushController.IsRushActive)
                            {
                                jpcRushController.StartRush();
                            }
                        }
                    }
                }
            }

            GUILayout.EndArea();
        }

        private void DrawRightPanel(Rect rect)
        {
            GUILayout.BeginArea(rect, _boxStyle);

            GUILayout.BeginHorizontal();
            GUILayout.Label("COINS", _headerStyle);
            if (audioManager != null)
            {
                string muteLabel = audioManager.IsMuted ? "SE: OFF" : "SE: ON";
                if (GUILayout.Button(muteLabel, _buttonStyle, GUILayout.Width(76), GUILayout.Height(26)))
                {
                    audioManager.ToggleMute();
                    saveDataManager?.Save();
                }
            }
            if (GUILayout.Button(_showDebugPanel ? "DEBUG ▲" : "DEBUG ▼", _buttonStyle, GUILayout.Width(90), GUILayout.Height(26)))
            {
                _showDebugPanel = !_showDebugPanel;
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(4);

            if (sessionState != null)
            {
                GUILayout.Label($"所持コイン: {sessionState.PlayerCoins:N0}", _labelStyle);
                if (recoveryManager != null && sessionState.PlayerCoins < recoveryManager.AutoRecoverCap)
                {
                    GUILayout.Label($"自然回復まで: {Mathf.CeilToInt(recoveryManager.SecondsUntilNextRecover)}秒", _labelStyle);
                }
            }

            if (visualSettingsManager != null)
            {
                string reflLabel = visualSettingsManager.CoinReflectionEnabled ? "メダル反射: ON" : "メダル反射: OFF";
                if (GUILayout.Button(reflLabel, _buttonStyle, GUILayout.Height(28)))
                {
                    visualSettingsManager.ToggleCoinReflection();
                    saveDataManager?.Save();
                }
            }

            // 枯渇時／救済補給ボタン（通常画面でも利用可能）
            if (recoveryManager != null)
            {
                GUILayout.Space(4);
                bool canRescue = recoveryManager.CanClaimRescue;
                string rescueText = canRescue
                    ? $"救済補給 (+{recoveryManager.RescueBonusCoins}枚 / Ad)"
                    : $"救済補給 準備中 ({Mathf.CeilToInt(recoveryManager.RescueCooldownRemaining)}s)";

                GUI.enabled = canRescue;
                if (GUILayout.Button(rescueText, _buttonStyle, GUILayout.Height(32)))
                {
                    recoveryManager.RequestRescueSupply();
                }
                GUI.enabled = true;
            }

            if (_showDebugPanel)
            {
                GUILayout.Space(8);
                GUILayout.Label("DEBUG: PROFILER & PAYOUT", _headerStyle);

                if (sessionState != null)
                {
                    GUILayout.Label($"IN: {sessionState.TotalInsertedCoins} / WIN: {sessionState.TotalWonCoins} / DANCES: {sessionState.TotalDancesCompleted}", _labelStyle);
                }

                if (coinPool != null)
                {
                    GUILayout.Label($"FPS: {_currentFps:F1} / FIELD: {coinPool.ActiveCoinCount} (Sleep: {coinPool.SleepingCoinCount})", _labelStyle);
                }

                if (payoutShooter != null && densityOptimizer != null)
                {
                    GUILayout.Label($"QUEUE: {payoutShooter.PendingTotalCoins} / MERGE: {densityOptimizer.TotalMergedBatches}", _labelStyle);
                }

                GUILayout.BeginHorizontal();
                if (GUILayout.Button("+10", _buttonStyle, GUILayout.Height(30))) payoutShooter?.EnqueuePayout(10);
                if (GUILayout.Button("+50", _buttonStyle, GUILayout.Height(30))) payoutShooter?.EnqueuePayout(50);
                if (GUILayout.Button("+100", _buttonStyle, GUILayout.Height(30))) payoutShooter?.EnqueuePayout(100);
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Refill +200", _buttonStyle, GUILayout.Height(30))) sessionState?.AddDebugCoins(200);
                if (GUILayout.Button("Reset Save", _buttonStyle, GUILayout.Height(30))) saveDataManager?.ResetSaveData();
                GUILayout.EndHorizontal();
            }

            GUILayout.EndArea();
        }

        private void DrawReserveSeedRow()
        {
            var queue = sessionState.ReserveQueue;
            int max = sessionState.MaxLotteryStock;

            GUILayout.BeginHorizontal();
            Color prevContent = GUI.contentColor;
            for (int i = 0; i < max; i++)
            {
                if (i < queue.Count)
                {
                    GUI.contentColor = GetSeedGuiColor(queue[i].SeedColor);
                    GUILayout.Box("●", _seedBadgeStyle, GUILayout.Width(22), GUILayout.Height(24));
                }
                else
                {
                    GUI.contentColor = new Color(0.45f, 0.45f, 0.45f, 0.7f);
                    GUILayout.Box("·", _seedBadgeStyle, GUILayout.Width(22), GUILayout.Height(24));
                }
            }
            GUI.contentColor = prevContent;
            GUILayout.EndHorizontal();
        }

        private static Color GetSeedGuiColor(ReserveSeedColor seedColor)
        {
            return seedColor switch
            {
                ReserveSeedColor.Blue => new Color(0.25f, 0.75f, 1f),
                ReserveSeedColor.Red => new Color(1f, 0.28f, 0.28f),
                ReserveSeedColor.Rainbow => Color.HSVToRGB((Time.time * 0.8f) % 1f, 0.85f, 1f),
                _ => new Color(0.95f, 0.92f, 0.80f)
            };
        }

        private void DrawJpcRushBanner()
        {
            float bannerW = Mathf.Clamp(Screen.width * 0.46f, 420f, 680f);
            float bannerH = 82f;
            Rect rect = new Rect((Screen.width - bannerW) * 0.5f, 14f, bannerW, bannerH);

            Color prevBg = GUI.backgroundColor;
            GUI.backgroundColor = jpcRushController.CurrentPhase == JpcRushController.RushPhase.JpAwarded
                ? Color.HSVToRGB((Time.time * 1.2f) % 1f, 0.85f, 1f)
                : new Color(0.18f, 0.08f, 0.30f, 0.92f);

            GUILayout.BeginArea(rect, _boxStyle);
            GUILayout.Label(jpcRushController.RushHeadline, _rushTitleStyle);
            GUILayout.Label(jpcRushController.RushSubline, _rushSubStyle);
            GUILayout.EndArea();

            GUI.backgroundColor = prevBg;
        }
    }
}
