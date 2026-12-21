using HamsterPusher.Audio;
using HamsterPusher.Core;
using HamsterPusher.Lottery;
using HamsterPusher.Mechanics;
using UnityEngine;

namespace HamsterPusher.UI
{
    public class PrototypeDebugHud : MonoBehaviour
    {
        private const float VirtualHeight = 720f;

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
        [SerializeField] private FieldGimmickManager gimmickManager;
        [SerializeField] private CageShopManager cageShopManager;
        [SerializeField] private TitleScreenController titleScreenController;

        [Header("Display Mode")]
        [SerializeField] private bool showDebugPanelOnStart = false;

        private static Rect _leftPanelRect;
        private static Rect _rightPanelRect;
        private static Rect _shopModalRect;
        private static bool _shopOpenStatic;
        private static float _lastUiScale = 1f;

        private bool _showDebugPanel;
        private bool _showShopModal;
        private float _fpsTimer;
        private int _fpsFrames;
        private float _currentFps = 60f;

        private GUIStyle _boxStyle;
        private GUIStyle _headerStyle;
        private GUIStyle _labelStyle;
        private GUIStyle _bannerStyle;
        private GUIStyle _guideStyle;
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
            if (_shopOpenStatic) return true;
            float scale = Mathf.Max(0.1f, _lastUiScale);
            Vector2 guiPos = new Vector2(screenPoint.x / scale, (Screen.height - screenPoint.y) / scale);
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

            _boxStyle = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(12, 12, 10, 10)
            };

            _headerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(1f, 0.9f, 0.35f) }
            };

            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                normal = { textColor = Color.white }
            };

            _bannerStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
                normal = { textColor = new Color(1f, 0.95f, 0.55f) }
            };

            _guideStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white }
            };

            _rushTitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 22,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
                normal = { textColor = new Color(1f, 0.92f, 0.25f) }
            };

            _rushSubStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
                normal = { textColor = Color.white }
            };

            _buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold
            };

            _seedBadgeStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
        }

        private void OnGUI()
        {
            if (TitleScreenController.IsTitleScreenOpen) return;
            EnsureStyles();

            // 仮想高さ 720px 基準で均一スケーリング + Screen.safeArea 対応（ノッチ・パンチホール・下部バー回避）
            float uiScale = Screen.height / VirtualHeight;
            _lastUiScale = uiScale;
            float vw = Screen.width / uiScale;
            float vh = VirtualHeight;

            Rect safe = Screen.safeArea;
            float safeLeft = Mathf.Max(14f, safe.xMin / uiScale + 8f);
            float safeRight = Mathf.Max(14f, (Screen.width - safe.xMax) / uiScale + 8f);
            float safeTop = Mathf.Max(12f, (Screen.height - safe.yMax) / uiScale + 6f);
            float safeBottom = Mathf.Max(10f, safe.yMin / uiScale + 6f);

            Matrix4x4 prevMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(uiScale, uiScale, 1f));

            float panelW = Mathf.Clamp(vw * 0.26f, 310f, 360f);
            float leftH = _showDebugPanel ? 470f : 265f;
            float rightH = _showDebugPanel ? 520f : 255f;

            _leftPanelRect = new Rect(safeLeft, safeTop, panelW, leftH);
            _rightPanelRect = new Rect(vw - panelW - safeRight, safeTop, panelW, rightH);

            DrawLeftPanel(_leftPanelRect);
            DrawRightPanel(_rightPanelRect);

            if (jpcRushController != null && jpcRushController.IsRushActive)
            {
                float maxCenterW = Mathf.Max(340f, vw - (panelW * 2f + safeLeft + safeRight + 24f));
                DrawJpcRushBanner(vw, safeTop, maxCenterW);
            }

            _shopOpenStatic = _showShopModal && cageShopManager != null;
            if (_shopOpenStatic)
            {
                DrawShopModal(vw, vh, safeLeft, safeRight, safeTop, safeBottom);
            }

            float guideW = Mathf.Min(vw - safeLeft - safeRight - 20f, 560f);
            float guideH = 36f;
            Rect guideRect = new Rect((vw - guideW) * 0.5f, vh - guideH - safeBottom, guideW, guideH);
            GUI.Box(guideRect, "画面中央をタップ／長押しでコイン投入（投入口は左右にスイング）", _guideStyle);

            GUI.matrix = prevMatrix;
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
                GUILayout.Space(2);
                DrawReserveSeedRow();

                int reqBalls = gimmickManager != null ? gimmickManager.BallsRequiredForJpc : 7;
                GUILayout.Space(4);
                GUILayout.Label($"BALLS (7個でJPC): {sessionState.CollectedBalls} / {reqBalls}", _labelStyle);
                DrawBallGaugeRow(sessionState.CollectedBalls, reqBalls);
            }

            GUILayout.Space(6);
            if (lotteryController != null)
            {
                GUILayout.Box(lotteryController.LastResultBanner, _bannerStyle, GUILayout.Height(46));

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

            GUILayout.Label("COINS & SETTINGS", _headerStyle);
            GUILayout.Space(4);

            if (sessionState != null)
            {
                GUILayout.Label($"所持コイン: {sessionState.PlayerCoins:N0}", _labelStyle);
                if (recoveryManager != null && sessionState.PlayerCoins < recoveryManager.AutoRecoverCap)
                {
                    GUILayout.Label($"自然回復まで: {Mathf.CeilToInt(recoveryManager.SecondsUntilNextRecover)}秒", _labelStyle);
                }
            }

            GUILayout.Space(4);
            GUILayout.BeginHorizontal();
            if (audioManager != null)
            {
                string muteLabel = audioManager.IsMuted ? "SE: OFF" : "SE: ON";
                if (GUILayout.Button(muteLabel, _buttonStyle, GUILayout.Height(28)))
                {
                    audioManager.ToggleMute();
                    saveDataManager?.Save();
                }
            }
            if (visualSettingsManager != null)
            {
                string reflLabel = visualSettingsManager.CoinReflectionEnabled ? "反射: ON" : "反射: OFF";
                if (GUILayout.Button(reflLabel, _buttonStyle, GUILayout.Height(28)))
                {
                    visualSettingsManager.ToggleCoinReflection();
                    saveDataManager?.Save();
                }
            }
            if (GUILayout.Button(_showDebugPanel ? "DEBUG ▲" : "DEBUG ▼", _buttonStyle, GUILayout.Height(28)))
            {
                _showDebugPanel = !_showDebugPanel;
            }
            if (titleScreenController != null)
            {
                bool canReturn = jpcRushController == null || !jpcRushController.IsRushActive;
                GUI.enabled = canReturn;
                if (GUILayout.Button("TITLE", _buttonStyle, GUILayout.Width(58), GUILayout.Height(28)))
                {
                    _showShopModal = false;
                    titleScreenController.ReturnToTitle();
                }
                GUI.enabled = true;
            }
            GUILayout.EndHorizontal();

            if (cageShopManager != null)
            {
                GUILayout.Space(5);
                string shopBtn = _showShopModal ? "ケージショップを閉じる" : "ケージショップ (SHOP)";
                if (GUILayout.Button(shopBtn, _buttonStyle, GUILayout.Height(32)))
                {
                    _showShopModal = !_showShopModal;
                }
            }

            if (recoveryManager != null)
            {
                GUILayout.Space(6);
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
                if (GUILayout.Button("Spawn Ball", _buttonStyle, GUILayout.Height(30))) gimmickManager?.TrySpawnBall();
                if (GUILayout.Button("Spawn Tower", _buttonStyle, GUILayout.Height(30))) gimmickManager?.SpawnCoinTower();
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Refill +200", _buttonStyle, GUILayout.Height(30))) sessionState?.AddDebugCoins(200);
                if (GUILayout.Button("Reset Save", _buttonStyle, GUILayout.Height(30))) saveDataManager?.ResetSaveData();
                GUILayout.EndHorizontal();
            }

            GUILayout.EndArea();
        }

        private void DrawBallGaugeRow(int collected, int required)
        {
            GUILayout.BeginHorizontal();
            Color prevContent = GUI.contentColor;
            for (int i = 0; i < required; i++)
            {
                if (i < collected)
                {
                    GUI.contentColor = new Color(1.0f, 0.86f, 0.20f);
                    GUILayout.Box("◉", _seedBadgeStyle, GUILayout.Width(28), GUILayout.Height(24));
                }
                else
                {
                    GUI.contentColor = new Color(0.45f, 0.45f, 0.45f, 0.7f);
                    GUILayout.Box("○", _seedBadgeStyle, GUILayout.Width(28), GUILayout.Height(24));
                }
            }
            GUI.contentColor = prevContent;
            GUILayout.EndHorizontal();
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

        private void DrawJpcRushBanner(float virtualWidth, float topY, float maxCenterW)
        {
            float bannerW = Mathf.Clamp(maxCenterW, 340f, 620f);
            float bannerH = 90f;
            Rect rect = new Rect((virtualWidth - bannerW) * 0.5f, topY, bannerW, bannerH);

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

        private void DrawShopModal(float vw, float vh, float safeLeft, float safeRight, float safeTop, float safeBottom)
        {
            float modalW = Mathf.Min(vw - safeLeft - safeRight - 40f, 780f);
            float modalH = Mathf.Min(vh - safeTop - safeBottom - 60f, 430f);
            _shopModalRect = new Rect((vw - modalW) * 0.5f, (vh - modalH) * 0.5f, modalW, modalH);

            Color prevBg = GUI.backgroundColor;
            GUI.backgroundColor = new Color(0.08f, 0.10f, 0.16f, 0.96f);
            GUILayout.BeginArea(_shopModalRect, _boxStyle);
            GUI.backgroundColor = prevBg;

            GUILayout.BeginHorizontal();
            int coins = sessionState != null ? sessionState.PlayerCoins : 0;
            GUILayout.Label($"ハムのケージショップ   所持コイン: {coins:N0} 枚", _headerStyle);
            if (GUILayout.Button("閉じる ×", _buttonStyle, GUILayout.Width(96), GUILayout.Height(30)))
            {
                _showShopModal = false;
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(8);

            GUILayout.BeginHorizontal();
            DrawShopColumn("左アイテム", CageItemSlot.LeftDecor, coins);
            GUILayout.Space(8);
            DrawShopColumn("右アイテム", CageItemSlot.RightDecor, coins);
            GUILayout.Space(8);
            DrawShopColumn("ステージテーマ", CageItemSlot.StageTheme, coins);
            GUILayout.EndHorizontal();

            GUILayout.EndArea();
        }

        private void DrawShopColumn(string title, CageItemSlot slot, int playerCoins)
        {
            GUILayout.BeginVertical(_boxStyle);
            GUILayout.Label(title, _headerStyle);
            GUILayout.Space(6);

            var catalog = cageShopManager.Catalog;
            for (int i = 0; i < catalog.Count; i++)
            {
                var item = catalog[i];
                if (item.Slot != slot) continue;

                bool owned = cageShopManager.IsOwned(item.Id);
                bool equipped = cageShopManager.IsEquipped(item);

                string label;
                bool interactable = true;
                if (equipped)
                {
                    label = $"[設置中] {item.DisplayName}";
                    interactable = false;
                }
                else if (owned)
                {
                    label = $"設置する: {item.DisplayName}";
                }
                else
                {
                    label = $"{item.DisplayName} ({item.Price:N0}枚)";
                    interactable = playerCoins >= item.Price;
                }

                GUI.enabled = interactable;
                if (GUILayout.Button(label, _buttonStyle, GUILayout.Height(46)))
                {
                    cageShopManager.TryPurchaseOrEquip(item);
                }
                GUI.enabled = true;
                GUILayout.Space(4);
            }

            GUILayout.EndVertical();
        }
    }
}
