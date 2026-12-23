using System.Collections.Generic;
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
        [SerializeField] private MissionManager missionManager;
        [SerializeField] private GameplayJuiceManager juiceManager;

        [Header("Display Mode")]
        [SerializeField] private bool showDebugPanelOnStart = false;

        private static Rect _leftPanelRect;
        private static Rect _rightPanelRect;
        private static Rect _shopModalRect;
        private static bool _shopOpenStatic;
        private static float _lastUiScale = 1f;

        private enum ActiveModal
        {
            None,
            Shop,
            Missions
        }

        private bool _showDebugPanel;
        private ActiveModal _activeModal = ActiveModal.None;
        private Vector2 _missionScroll;
        private Vector2 _shopScrollLeft;
        private Vector2 _shopScrollRight;
        private Vector2 _shopScrollTheme;
        private float _resetConfirmTimer;
        private float _quitConfirmTimer;
        private float _fpsTimer;
        private int _fpsFrames;
        private float _currentFps = 60f;

        // Cute procedural arcade UI textures
        private Texture2D _panelTex;
        private Texture2D _subBoxTex;
        private Texture2D _creamModalTex;
        private Texture2D _creamCardTex;
        private Texture2D _btnDarkTex;
        private Texture2D _btnPinkTex;
        private Texture2D _btnGoldTex;
        private Texture2D _btnCreamTex;
        private Texture2D _guideTex;
        private Texture2D _barBgTex;
        private Texture2D _barFillTex;
        private readonly List<Texture2D> _generatedTextures = new List<Texture2D>();

        private GUIStyle _boxStyle;
        private GUIStyle _headerStyle;
        private GUIStyle _labelStyle;
        private GUIStyle _smallGoldStyle;
        private GUIStyle _bannerStyle;
        private GUIStyle _guideStyle;
        private GUIStyle _rushTitleStyle;
        private GUIStyle _rushSubStyle;
        private GUIStyle _buttonStyle;
        private GUIStyle _pinkButtonStyle;
        private GUIStyle _goldButtonStyle;
        private GUIStyle _creamButtonStyle;
        private GUIStyle _seedBadgeStyle;
        private GUIStyle _modalHeaderStyle;
        private GUIStyle _modalTitleStyle;
        private GUIStyle _modalBodyStyle;

        private void Awake()
        {
            _showDebugPanel = showDebugPanelOnStart;
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _generatedTextures.Count; i++)
            {
                if (_generatedTextures[i] != null) Destroy(_generatedTextures[i]);
            }
            _generatedTextures.Clear();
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
            if (_resetConfirmTimer > 0f)
            {
                _resetConfirmTimer = Mathf.Max(0f, _resetConfirmTimer - Time.unscaledDeltaTime);
            }
            if (_quitConfirmTimer > 0f)
            {
                _quitConfirmTimer = Mathf.Max(0f, _quitConfirmTimer - Time.unscaledDeltaTime);
            }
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

            Color goldRim = new Color(0.96f, 0.78f, 0.24f, 0.92f);
            Color choco = new Color(0.35f, 0.18f, 0.09f, 1f);

            _panelTex = CreateRoundedTex(256, 256, 24, 4,
                new Color(0.12f, 0.15f, 0.28f, 0.88f),
                new Color(0.07f, 0.09f, 0.18f, 0.90f),
                goldRim, false);

            _subBoxTex = CreateRoundedTex(192, 64, 14, 2,
                new Color(0.16f, 0.20f, 0.36f, 0.90f),
                new Color(0.10f, 0.12f, 0.24f, 0.92f),
                new Color(0.96f, 0.78f, 0.24f, 0.55f), false);

            _creamModalTex = CreateRoundedTex(512, 320, 32, 6,
                new Color(1.00f, 0.99f, 0.93f, 0.98f),
                new Color(1.00f, 0.93f, 0.76f, 0.98f),
                choco, false);

            _creamCardTex = CreateRoundedTex(256, 128, 18, 3,
                new Color(1.00f, 0.99f, 0.96f, 0.96f),
                new Color(0.99f, 0.94f, 0.83f, 0.96f),
                new Color(0.65f, 0.42f, 0.22f, 0.55f), false);

            _btnDarkTex = CreateRoundedTex(160, 44, 16, 3,
                new Color(0.24f, 0.29f, 0.48f, 0.95f),
                new Color(0.15f, 0.19f, 0.34f, 0.95f),
                new Color(0.96f, 0.80f, 0.30f, 0.75f), true);

            _btnPinkTex = CreateRoundedTex(180, 46, 18, 3,
                new Color(1.00f, 0.58f, 0.74f, 1f),
                new Color(0.92f, 0.38f, 0.58f, 1f),
                choco, true);

            _btnGoldTex = CreateRoundedTex(180, 46, 18, 3,
                new Color(1.00f, 0.82f, 0.24f, 1f),
                new Color(0.96f, 0.56f, 0.14f, 1f),
                choco, true);

            _btnCreamTex = CreateRoundedTex(180, 46, 18, 3,
                new Color(1.00f, 0.98f, 0.92f, 0.98f),
                new Color(0.98f, 0.90f, 0.74f, 0.98f),
                choco, true);

            _guideTex = CreateRoundedTex(360, 42, 18, 3,
                new Color(0.12f, 0.15f, 0.28f, 0.86f),
                new Color(0.08f, 0.10f, 0.20f, 0.88f),
                new Color(0.96f, 0.78f, 0.24f, 0.72f), false);

            _barBgTex = CreateSolidTex(new Color(0.06f, 0.08f, 0.14f, 0.85f));
            _barFillTex = CreateSolidTex(new Color(1.00f, 0.76f, 0.20f, 1f));

            _boxStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = _panelTex },
                border = new RectOffset(24, 24, 24, 24),
                padding = new RectOffset(14, 14, 12, 12)
            };

            _headerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(1f, 0.90f, 0.32f) }
            };

            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.98f, 0.98f, 1f) }
            };

            _smallGoldStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(1f, 0.88f, 0.45f) }
            };

            _bannerStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
                normal = { background = _subBoxTex, textColor = new Color(1f, 0.96f, 0.62f) },
                border = new RectOffset(14, 14, 14, 14)
            };

            _guideStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { background = _guideTex, textColor = new Color(1f, 0.98f, 0.88f) },
                border = new RectOffset(18, 18, 18, 18)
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
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { background = _btnDarkTex, textColor = Color.white },
                hover = { background = _btnDarkTex, textColor = new Color(1f, 0.94f, 0.65f) },
                active = { background = _btnDarkTex, textColor = Color.white },
                border = new RectOffset(16, 16, 16, 16)
            };

            _pinkButtonStyle = new GUIStyle(_buttonStyle)
            {
                fontSize = 14,
                normal = { background = _btnPinkTex, textColor = Color.white },
                hover = { background = _btnPinkTex, textColor = Color.white },
                active = { background = _btnPinkTex, textColor = new Color(1f, 0.95f, 0.85f) },
                border = new RectOffset(18, 18, 18, 18)
            };

            _goldButtonStyle = new GUIStyle(_buttonStyle)
            {
                fontSize = 14,
                normal = { background = _btnGoldTex, textColor = Color.white },
                hover = { background = _btnGoldTex, textColor = Color.white },
                active = { background = _btnGoldTex, textColor = Color.white },
                border = new RectOffset(18, 18, 18, 18)
            };

            _creamButtonStyle = new GUIStyle(_buttonStyle)
            {
                fontSize = 13,
                wordWrap = true,
                normal = { background = _btnCreamTex, textColor = choco },
                hover = { background = _btnCreamTex, textColor = choco },
                active = { background = _btnCreamTex, textColor = choco },
                border = new RectOffset(18, 18, 18, 18)
            };

            _seedBadgeStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { background = _subBoxTex },
                border = new RectOffset(10, 10, 10, 10)
            };

            _modalHeaderStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 20,
                fontStyle = FontStyle.Bold,
                normal = { textColor = choco }
            };

            _modalTitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                normal = { textColor = choco }
            };

            _modalBodyStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.45f, 0.26f, 0.14f) }
            };
        }

        private void OnGUI()
        {
            if (TitleScreenController.IsTitleScreenOpen) return;
            EnsureStyles();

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
            float leftH = _showDebugPanel ? 548f : 348f;
            float rightH = _showDebugPanel ? 626f : 362f;

            _leftPanelRect = new Rect(safeLeft, safeTop, panelW, leftH);
            _rightPanelRect = new Rect(vw - panelW - safeRight, safeTop, panelW, rightH);

            DrawLeftPanel(_leftPanelRect);
            DrawRightPanel(_rightPanelRect);

            if (jpcRushController != null && jpcRushController.IsRushActive)
            {
                float maxCenterW = Mathf.Max(340f, vw - (panelW * 2f + safeLeft + safeRight + 24f));
                DrawJpcRushBanner(vw, safeTop, maxCenterW);
            }

            _shopOpenStatic = _activeModal != ActiveModal.None;
            if (_activeModal == ActiveModal.Shop && cageShopManager != null)
            {
                DrawShopModal(vw, vh, safeLeft, safeRight, safeTop, safeBottom);
            }
            else if (_activeModal == ActiveModal.Missions && missionManager != null)
            {
                DrawMissionModal(vw, vh, safeLeft, safeRight, safeTop, safeBottom);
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
            GUILayout.Label("★ HAMSTER DANCING", _headerStyle);
            GUILayout.Space(2);

            if (sessionState != null)
            {
                // Hamster Rank (なかよし度)
                GUILayout.Label($"RANK Lv.{sessionState.HamsterRank} [{sessionState.HamsterRankTitle}]", _smallGoldStyle);
                Rect barRect = GUILayoutUtility.GetRect(10f, 7f, GUILayout.ExpandWidth(true));
                GUI.DrawTexture(barRect, _barBgTex);
                GUI.DrawTexture(new Rect(barRect.x, barRect.y, barRect.width * sessionState.HamsterRankProgress01, barRect.height), _barFillTex);
                GUILayout.Space(4);

                GUILayout.Label($"JP: {Mathf.FloorToInt(sessionState.ProgressiveJp):N0}  (BEST: {sessionState.BestRushStreak}連)", _labelStyle);
                GUILayout.Label($"STOCK: {sessionState.LotteryStock} / {sessionState.MaxLotteryStock}", _labelStyle);
                GUILayout.Space(2);
                DrawReserveSeedRow();

                int reqBalls = gimmickManager != null ? gimmickManager.BallsRequiredForJpc : 7;
                GUILayout.Space(4);
                GUILayout.Label($"BALLS (7個で即JPC!): {sessionState.CollectedBalls} / {reqBalls}", _labelStyle);
                DrawBallGaugeRow(sessionState.CollectedBalls, reqBalls);

                // ひまわりフィーバーゲージ
                GUILayout.Space(4);
                string feverLabel = sessionState.IsFeverActive
                    ? $"★ FEVER TIME! 残り {Mathf.CeilToInt(sessionState.FeverTimeRemaining)}秒 ★"
                    : $"FEVER ゲージ ({Mathf.RoundToInt(sessionState.FeverGaugeProgress01 * 100f)}%)";
                GUILayout.Label(feverLabel, _smallGoldStyle);
                Rect fBar = GUILayoutUtility.GetRect(10f, 8f, GUILayout.ExpandWidth(true));
                GUI.DrawTexture(fBar, _barBgTex);
                Color prevCol = GUI.color;
                if (sessionState.IsFeverActive)
                {
                    GUI.color = Color.HSVToRGB(Mathf.Repeat(Time.time * 0.9f, 1f), 0.85f, 1f);
                }
                GUI.DrawTexture(new Rect(fBar.x, fBar.y, fBar.width * sessionState.FeverGaugeProgress01, fBar.height), _barFillTex);
                GUI.color = prevCol;
            }

            GUILayout.Space(6);
            if (lotteryController != null)
            {
                GUILayout.Box(lotteryController.LastResultBanner, _bannerStyle, GUILayout.Height(46));

                if (_showDebugPanel)
                {
                    GUILayout.Space(8);
                    GUILayout.Label("DEBUG: DANCE & JPC", _headerStyle);
                    if (GUILayout.Button("+1 Random Dance Stock", _buttonStyle, GUILayout.Height(28)))
                    {
                        lotteryController.EnqueueRandomDebugTicket();
                    }

                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("Medium (+40)", _buttonStyle, GUILayout.Height(28)))
                    {
                        lotteryController.EnqueueDebugTicket(DanceOutcomeType.MediumWin);
                    }
                    if (GUILayout.Button("Big (+100)", _buttonStyle, GUILayout.Height(28)))
                    {
                        lotteryController.EnqueueDebugTicket(DanceOutcomeType.BigWin);
                    }
                    GUILayout.EndHorizontal();

                    if (GUILayout.Button("Force JPC (収穫ラッシュ)", _buttonStyle, GUILayout.Height(28)))
                    {
                        lotteryController.EnqueueDebugTicket(DanceOutcomeType.JpcTrigger);
                    }

                    if (jpcRushController != null)
                    {
                        if (GUILayout.Button("Start JPC + 次回おかわり確定", _buttonStyle, GUILayout.Height(28)))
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

            GUILayout.Label("★ COINS & MENU", _headerStyle);
            GUILayout.Space(4);

            if (sessionState != null)
            {
                GUILayout.Label($"所持コイン: {sessionState.PlayerCoins:N0} 枚", _labelStyle);
                if (recoveryManager != null && sessionState.PlayerCoins < recoveryManager.AutoRecoverCap)
                {
                    GUILayout.Label($"自然回復まで: {Mathf.CeilToInt(recoveryManager.SecondsUntilNextRecover)}秒 (上限{recoveryManager.AutoRecoverCap})", _smallGoldStyle);
                }
            }

            GUILayout.Space(6);
            // Row 1: SE / BGM / Vibration
            GUILayout.BeginHorizontal();
            if (audioManager != null)
            {
                string muteLabel = audioManager.IsMuted ? "SE: OFF" : "SE: ON";
                if (GUILayout.Button(muteLabel, _buttonStyle, GUILayout.Height(28)))
                {
                    audioManager.ToggleMute();
                    saveDataManager?.Save();
                }
                string bgmLabel = audioManager.IsBgmMuted ? "BGM: OFF" : "BGM: ON";
                if (GUILayout.Button(bgmLabel, _buttonStyle, GUILayout.Height(28)))
                {
                    audioManager.ToggleBgmMute();
                    saveDataManager?.Save();
                }
            }
            if (juiceManager == null) juiceManager = GameplayJuiceManager.Instance;
            if (juiceManager != null)
            {
                string vibLabel = juiceManager.VibrationEnabled ? "振動: ON" : "振動: OFF";
                if (GUILayout.Button(vibLabel, _buttonStyle, GUILayout.Height(28)))
                {
                    juiceManager.ToggleVibration();
                    saveDataManager?.Save();
                }
            }
            GUILayout.EndHorizontal();

            // Row 2: Reflection / DEBUG
            GUILayout.Space(3);
            GUILayout.BeginHorizontal();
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
            GUILayout.EndHorizontal();

            // Row 3: Shop / Mission (cute colored buttons)
            GUILayout.Space(6);
            GUILayout.BeginHorizontal();
            if (cageShopManager != null)
            {
                string shopBtn = _activeModal == ActiveModal.Shop ? "閉じる" : "★ ショップ";
                if (GUILayout.Button(shopBtn, _pinkButtonStyle, GUILayout.Height(36)))
                {
                    ToggleModal(ActiveModal.Shop);
                }
            }
            if (missionManager == null) missionManager = FindFirstObjectByType<MissionManager>();
            if (missionManager != null)
            {
                int claimable = missionManager.ClaimableCount;
                string misLabel = _activeModal == ActiveModal.Missions
                    ? "閉じる"
                    : (claimable > 0 ? $"★ ミッション({claimable})" : "ミッション");
                GUIStyle misStyle = (claimable > 0 && _activeModal != ActiveModal.Missions) ? _goldButtonStyle : _pinkButtonStyle;
                if (GUILayout.Button(misLabel, misStyle, GUILayout.Height(36)))
                {
                    ToggleModal(ActiveModal.Missions);
                }
            }
            GUILayout.EndHorizontal();

            if (recoveryManager != null)
            {
                GUILayout.Space(6);
                bool canRescue = recoveryManager.CanClaimRescue;
                string rescueText = canRescue
                    ? $"救済補給 (+{recoveryManager.RescueBonusCoins}枚 / Ad)"
                    : $"救済補給 準備中 ({Mathf.CeilToInt(recoveryManager.RescueCooldownRemaining)}s)";

                GUI.enabled = canRescue;
                if (GUILayout.Button(rescueText, _buttonStyle, GUILayout.Height(30)))
                {
                    recoveryManager.RequestRescueSupply();
                }
                GUI.enabled = true;
            }

            // Row 4: Return to Title / Quit Game (easy to tap on fullscreen Android)
            GUILayout.Space(6);
            GUILayout.BeginHorizontal();
            if (titleScreenController != null)
            {
                bool canReturn = jpcRushController == null || !jpcRushController.IsRushActive;
                GUI.enabled = canReturn;
                if (GUILayout.Button("タイトルへ戻る", _buttonStyle, GUILayout.Height(32)))
                {
                    CloseActiveModal();
                    _quitConfirmTimer = 0f;
                    titleScreenController.ReturnToTitle();
                }
                GUI.enabled = true;
            }
            string quitLabel = _quitConfirmTimer > 0f ? "本当に終了?" : "ゲーム終了";
            GUIStyle quitStyle = _quitConfirmTimer > 0f ? _pinkButtonStyle : _buttonStyle;
            if (GUILayout.Button(quitLabel, quitStyle, GUILayout.Height(32)))
            {
                if (_quitConfirmTimer > 0f)
                {
                    _quitConfirmTimer = 0f;
                    QuitApplicationSafe();
                }
                else
                {
                    _quitConfirmTimer = 3.0f;
                }
            }
            GUILayout.EndHorizontal();

            if (_showDebugPanel)
            {
                GUILayout.Space(8);
                GUILayout.Label("DEBUG: PROFILER & PAYOUT", _headerStyle);

                if (sessionState != null)
                {
                    GUILayout.Label($"IN: {sessionState.TotalInsertedCoins} / WIN: {sessionState.TotalWonCoins} / DANCES: {sessionState.TotalDancesCompleted}", _smallGoldStyle);
                }

                if (coinPool != null)
                {
                    GUILayout.Label($"FPS: {_currentFps:F1} / FIELD: {coinPool.ActiveCoinCount} (Sleep: {coinPool.SleepingCoinCount})", _smallGoldStyle);
                }

                if (payoutShooter != null && densityOptimizer != null)
                {
                    GUILayout.Label($"QUEUE: {payoutShooter.PendingTotalCoins} / MERGE: {densityOptimizer.TotalMergedBatches}", _smallGoldStyle);
                }

                GUILayout.BeginHorizontal();
                if (GUILayout.Button("+10", _buttonStyle, GUILayout.Height(28))) payoutShooter?.EnqueuePayout(10);
                if (GUILayout.Button("+50", _buttonStyle, GUILayout.Height(28))) payoutShooter?.EnqueuePayout(50);
                if (GUILayout.Button("+100", _buttonStyle, GUILayout.Height(28))) payoutShooter?.EnqueuePayout(100);
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Spawn Ball", _buttonStyle, GUILayout.Height(28))) gimmickManager?.TrySpawnBall();
                if (GUILayout.Button("Spawn Tower", _buttonStyle, GUILayout.Height(28))) gimmickManager?.SpawnCoinTower();
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Refill +200", _buttonStyle, GUILayout.Height(28))) sessionState?.AddDebugCoins(200);
                string resetLabel = _resetConfirmTimer > 0f ? "本当にリセット?" : "Reset Save";
                GUIStyle resetStyle = _resetConfirmTimer > 0f ? _pinkButtonStyle : _buttonStyle;
                if (GUILayout.Button(resetLabel, resetStyle, GUILayout.Height(28)))
                {
                    if (_resetConfirmTimer > 0f)
                    {
                        _resetConfirmTimer = 0f;
                        saveDataManager?.ResetSaveData();
                    }
                    else
                    {
                        _resetConfirmTimer = 3.0f;
                    }
                }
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
                    GUILayout.Box("◉", _seedBadgeStyle, GUILayout.Width(32), GUILayout.Height(26));
                }
                else
                {
                    GUI.contentColor = new Color(0.55f, 0.60f, 0.72f, 0.75f);
                    GUILayout.Box("○", _seedBadgeStyle, GUILayout.Width(32), GUILayout.Height(26));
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
            float slotW = max <= 5 ? 46f : 24f;
            for (int i = 0; i < max; i++)
            {
                if (i < queue.Count)
                {
                    GUI.contentColor = GetSeedGuiColor(queue[i].SeedColor);
                    GUILayout.Box("●", _seedBadgeStyle, GUILayout.Width(slotW), GUILayout.Height(28));
                }
                else
                {
                    GUI.contentColor = new Color(0.50f, 0.54f, 0.66f, 0.7f);
                    GUILayout.Box("·", _seedBadgeStyle, GUILayout.Width(slotW), GUILayout.Height(28));
                }
            }
            GUI.contentColor = prevContent;
            GUILayout.EndHorizontal();
        }

        private static Color GetSeedGuiColor(ReserveSeedColor seedColor)
        {
            return seedColor switch
            {
                ReserveSeedColor.Blue => new Color(0.25f, 0.78f, 1f),
                ReserveSeedColor.Red => new Color(1f, 0.30f, 0.30f),
                ReserveSeedColor.Rainbow => Color.HSVToRGB((Time.time * 0.8f) % 1f, 0.85f, 1f),
                _ => new Color(0.98f, 0.94f, 0.80f)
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
                : new Color(0.55f, 0.28f, 0.85f, 0.95f);

            GUILayout.BeginArea(rect, _boxStyle);
            GUILayout.Label(jpcRushController.RushHeadline, _rushTitleStyle);
            GUILayout.Label(jpcRushController.RushSubline, _rushSubStyle);
            GUILayout.EndArea();

            GUI.backgroundColor = prevBg;
        }

        private void DrawShopModal(float vw, float vh, float safeLeft, float safeRight, float safeTop, float safeBottom)
        {
            float modalW = Mathf.Min(vw - safeLeft - safeRight - 36f, 860f);
            float modalH = Mathf.Min(vh - safeTop - safeBottom - 44f, 520f);
            _shopModalRect = new Rect((vw - modalW) * 0.5f, (vh - modalH) * 0.5f, modalW, modalH);

            GUI.DrawTexture(_shopModalRect, _creamModalTex, ScaleMode.StretchToFill);

            Rect inner = new Rect(_shopModalRect.x + 22f, _shopModalRect.y + 18f, _shopModalRect.width - 44f, _shopModalRect.height - 36f);
            GUILayout.BeginArea(inner);

            GUILayout.BeginHorizontal();
            int coins = sessionState != null ? sessionState.PlayerCoins : 0;
            GUILayout.Label($"★ ハムのケージショップ（全30種）   所持コイン: {coins:N0} 枚", _modalHeaderStyle);
            if (GUILayout.Button("閉じる ×", _creamButtonStyle, GUILayout.Width(104), GUILayout.Height(34)))
            {
                CloseActiveModal();
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(8);

            GUILayout.BeginHorizontal();
            DrawShopColumn("左アイテム (10)", CageItemSlot.LeftDecor, coins, ref _shopScrollLeft);
            GUILayout.Space(8);
            DrawShopColumn("右アイテム (10)", CageItemSlot.RightDecor, coins, ref _shopScrollRight);
            GUILayout.Space(8);
            DrawShopColumn("ステージテーマ (10)", CageItemSlot.StageTheme, coins, ref _shopScrollTheme);
            GUILayout.EndHorizontal();

            GUILayout.EndArea();
        }

        private void DrawShopColumn(string title, CageItemSlot slot, int playerCoins, ref Vector2 scrollPos)
        {
            var colStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = _creamCardTex },
                border = new RectOffset(18, 18, 18, 18),
                padding = new RectOffset(10, 10, 10, 10)
            };

            GUILayout.BeginVertical(colStyle);
            GUILayout.Label(title, _modalTitleStyle);
            GUILayout.Space(6);

            scrollPos = GUILayout.BeginScrollView(scrollPos);
            var catalog = cageShopManager.Catalog;
            for (int i = 0; i < catalog.Count; i++)
            {
                var item = catalog[i];
                if (item.Slot != slot) continue;

                bool owned = cageShopManager.IsOwned(item.Id);
                bool equipped = cageShopManager.IsEquipped(item);

                string bonusLine = string.IsNullOrEmpty(item.BonusText) ? "" : $"\n[{item.BonusText}]";
                string label;
                bool interactable = true;
                GUIStyle btnStyle = _creamButtonStyle;

                if (equipped)
                {
                    label = $"★ 設置中: {item.DisplayName}{bonusLine}";
                    interactable = false;
                    btnStyle = _pinkButtonStyle;
                }
                else if (owned)
                {
                    label = $"設置する: {item.DisplayName}{bonusLine}";
                    btnStyle = _goldButtonStyle;
                }
                else
                {
                    label = $"{item.DisplayName} ({item.Price:N0}枚){bonusLine}";
                    interactable = playerCoins >= item.Price;
                }

                GUI.enabled = interactable;
                if (GUILayout.Button(label, btnStyle, GUILayout.Height(52)))
                {
                    cageShopManager.TryPurchaseOrEquip(item);
                }
                GUI.enabled = true;
                GUILayout.Space(4);
            }
            GUILayout.EndScrollView();

            GUILayout.EndVertical();
        }

        private void ToggleModal(ActiveModal modal)
        {
            _activeModal = (_activeModal == modal) ? ActiveModal.None : modal;
        }

        private void CloseActiveModal()
        {
            _activeModal = ActiveModal.None;
        }

        private void QuitApplicationSafe()
        {
            saveDataManager?.Save();
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void DrawMissionModal(float vw, float vh, float safeLeft, float safeRight, float safeTop, float safeBottom)
        {
            float modalW = Mathf.Min(vw - safeLeft - safeRight - 40f, 720f);
            float modalH = Mathf.Min(vh - safeTop - safeBottom - 56f, 470f);
            _shopModalRect = new Rect((vw - modalW) * 0.5f, (vh - modalH) * 0.5f, modalW, modalH);

            GUI.DrawTexture(_shopModalRect, _creamModalTex, ScaleMode.StretchToFill);

            Rect inner = new Rect(_shopModalRect.x + 22f, _shopModalRect.y + 18f, _shopModalRect.width - 44f, _shopModalRect.height - 36f);
            GUILayout.BeginArea(inner);

            GUILayout.BeginHorizontal();
            GUILayout.Label($"★ ミッション＆実績（未受取: {missionManager.ClaimableCount}件）", _modalHeaderStyle);
            if (GUILayout.Button("閉じる ×", _creamButtonStyle, GUILayout.Width(104), GUILayout.Height(34)))
            {
                CloseActiveModal();
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(8);
            var rowCardStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = _creamCardTex },
                border = new RectOffset(18, 18, 18, 18),
                padding = new RectOffset(12, 12, 8, 8)
            };

            _missionScroll = GUILayout.BeginScrollView(_missionScroll);
            var list = missionManager.Missions;
            for (int i = 0; i < list.Count; i++)
            {
                var def = list[i];
                int cur = Mathf.Min(def.Target, missionManager.GetCurrentValue(def.Metric));
                bool claimed = missionManager.IsClaimed(def.Id);
                bool claimable = missionManager.IsClaimable(def);

                GUILayout.BeginHorizontal(rowCardStyle);
                GUILayout.BeginVertical();
                GUILayout.Label(def.Title, _modalTitleStyle);
                GUILayout.Label($"進捗: {cur:N0} / {def.Target:N0}   報酬: +{def.RewardCoins:N0}枚", _modalBodyStyle);
                GUILayout.EndVertical();

                if (claimed)
                {
                    GUI.enabled = false;
                    GUILayout.Button("受取済", _creamButtonStyle, GUILayout.Width(128), GUILayout.Height(42));
                    GUI.enabled = true;
                }
                else if (claimable)
                {
                    if (GUILayout.Button($"★ 受取 +{def.RewardCoins}枚!", _goldButtonStyle, GUILayout.Width(128), GUILayout.Height(42)))
                    {
                        missionManager.TryClaim(def.Id);
                    }
                }
                else
                {
                    GUI.enabled = false;
                    GUILayout.Button("挑戦中", _creamButtonStyle, GUILayout.Width(128), GUILayout.Height(42));
                    GUI.enabled = true;
                }
                GUILayout.EndHorizontal();
                GUILayout.Space(4);
            }
            GUILayout.EndScrollView();

            GUILayout.EndArea();
        }

        // --- Procedural Cute Arcade UI Texture Generators ---

        private Texture2D RegisterTex(Texture2D tex)
        {
            _generatedTextures.Add(tex);
            return tex;
        }

        private Texture2D CreateSolidTex(Color col)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            for (int y = 0; y < 2; y++)
                for (int x = 0; x < 2; x++)
                    tex.SetPixel(x, y, col);
            tex.Apply();
            return RegisterTex(tex);
        }

        private Texture2D CreateRoundedTex(int w, int h, int radius, int border, Color topFill, Color bottomFill, Color borderCol, bool glossy)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float r = Mathf.Min(radius, Mathf.Min(w, h) * 0.5f - 1f);
            float innerR = Mathf.Max(1f, r - border);

            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                Color fill = Color.Lerp(bottomFill, topFill, v);
                if (glossy && v > 0.54f)
                {
                    fill = Color.Lerp(fill, Color.white, Mathf.SmoothStep(0.54f, 0.90f, v) * 0.22f);
                }

                for (int x = 0; x < w; x++)
                {
                    float dOut = RoundedBoxDist(x + 0.5f, y + 0.5f, w, h, r);
                    if (dOut > 1f) { tex.SetPixel(x, y, Color.clear); continue; }
                    float a = Mathf.Clamp01(1f - dOut);
                    float dIn = RoundedBoxDist(x + 0.5f, y + 0.5f, w - border * 2f, h - border * 2f, innerR, border, border);
                    Color c = dIn > 0f ? Color.Lerp(fill, borderCol, Mathf.Clamp01(dIn)) : fill;
                    c.a *= a;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return RegisterTex(tex);
        }

        private static float RoundedBoxDist(float px, float py, float w, float h, float r, float ox = 0f, float oy = 0f)
        {
            float cx = ox + w * 0.5f;
            float cy = oy + h * 0.5f;
            float dx = Mathf.Abs(px - cx) - (w * 0.5f - r);
            float dy = Mathf.Abs(py - cy) - (h * 0.5f - r);
            return Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f))
                 + Mathf.Min(Mathf.Max(dx, dy), 0f) - r;
        }
    }
}
