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

        private static Rect _leftPanelRect;
        private static Rect _rightPanelRect;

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
            float leftH = Mathf.Clamp(Screen.height * 0.66f, 390f, 540f);
            float rightH = Mathf.Clamp(Screen.height * 0.74f, 430f, 580f);

            _leftPanelRect = new Rect(margin, margin, panelW, leftH);
            _rightPanelRect = new Rect(Screen.width - panelW - margin, margin, panelW, rightH);

            DrawLeftPanel(_leftPanelRect);
            DrawRightPanel(_rightPanelRect);

            if (jpcRushController != null && jpcRushController.IsRushActive)
            {
                DrawJpcRushBanner();
            }

            float guideW = Mathf.Min(Screen.width * 0.52f, 640f);
            float guideH = 38f;
            Rect guideRect = new Rect((Screen.width - guideW) * 0.5f, Screen.height - guideH - 12f, guideW, guideH);
            GUI.Box(guideRect, "画面中央をタップ/長押しでコイン投入・左右スワイプで照準 (PC: Space連射)", _boxStyle);
        }

        private void DrawLeftPanel(Rect rect)
        {
            GUILayout.BeginArea(rect, _boxStyle);
            GUILayout.Label("HAMSTER DANCING (M3)", _headerStyle);
            GUILayout.Space(4);

            if (sessionState != null)
            {
                GUILayout.Label($"PROGRESSIVE JP: {Mathf.FloorToInt(sessionState.ProgressiveJp):N0}", _labelStyle);
                GUILayout.Label($"STOCK: {sessionState.LotteryStock} / {sessionState.MaxLotteryStock}  (HITS: {sessionState.TotalChuckerHits})", _labelStyle);

                // ひまわりの種・保留アイコン列（最大10）
                GUILayout.Space(4);
                DrawReserveSeedRow();
            }

            GUILayout.Space(8);
            if (lotteryController != null)
            {
                GUILayout.Box(lotteryController.LastResultBanner, _bannerStyle, GUILayout.Height(48));
                GUILayout.Space(8);

                GUILayout.Label("TEST DANCE LOTTERY", _headerStyle);
                if (GUILayout.Button("+1 Random Dance Stock", _buttonStyle, GUILayout.Height(32)))
                {
                    lotteryController.EnqueueRandomDebugTicket();
                }

                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Medium (+40)", _buttonStyle, GUILayout.Height(32)))
                {
                    lotteryController.EnqueueDebugTicket(DanceOutcomeType.MediumWin);
                }
                if (GUILayout.Button("Big (+100)", _buttonStyle, GUILayout.Height(32)))
                {
                    lotteryController.EnqueueDebugTicket(DanceOutcomeType.BigWin);
                }
                GUILayout.EndHorizontal();

                if (GUILayout.Button("Force JPC (収穫ラッシュ)", _buttonStyle, GUILayout.Height(32)))
                {
                    lotteryController.EnqueueDebugTicket(DanceOutcomeType.JpcTrigger);
                }

                if (jpcRushController != null)
                {
                    if (GUILayout.Button("Start JPC + 次回おかわり確定", _buttonStyle, GUILayout.Height(32)))
                    {
                        jpcRushController.ArmGuaranteedRevivalForTest();
                        if (!jpcRushController.IsRushActive)
                        {
                            jpcRushController.StartRush();
                        }
                    }
                }
            }

            GUILayout.EndArea();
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

        private void DrawRightPanel(Rect rect)
        {
            GUILayout.BeginArea(rect, _boxStyle);
            GUILayout.Label("COINS & PROFILER", _headerStyle);
            GUILayout.Space(4);

            if (sessionState != null)
            {
                GUILayout.Label($"COINS: {sessionState.PlayerCoins:N0}", _labelStyle);
                GUILayout.Label($"IN: {sessionState.TotalInsertedCoins} / WIN: {sessionState.TotalWonCoins}", _labelStyle);
                GUILayout.Label($"DANCES: {sessionState.TotalDancesCompleted} / BEST RUSH: {sessionState.BestRushStreak}連", _labelStyle);
            }

            if (coinPool != null)
            {
                GUILayout.Label($"FPS: {_currentFps:F1}", _labelStyle);
                GUILayout.Label($"FIELD COINS: {coinPool.ActiveCoinCount} (Sleep: {coinPool.SleepingCoinCount})", _labelStyle);
            }

            if (payoutShooter != null)
            {
                GUILayout.Label($"PAYOUT QUEUE: {payoutShooter.PendingTotalCoins}", _labelStyle);
            }

            if (densityOptimizer != null)
            {
                GUILayout.Label($"HIGH-VAL MERGES: {densityOptimizer.TotalMergedBatches}", _labelStyle);
            }

            GUILayout.Space(8);
            GUILayout.Label("TEST PAYOUT", _headerStyle);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+10", _buttonStyle, GUILayout.Height(34))) payoutShooter?.EnqueuePayout(10);
            if (GUILayout.Button("+50", _buttonStyle, GUILayout.Height(34))) payoutShooter?.EnqueuePayout(50);
            if (GUILayout.Button("+100", _buttonStyle, GUILayout.Height(34))) payoutShooter?.EnqueuePayout(100);
            GUILayout.EndHorizontal();

            GUILayout.Space(6);
            if (GUILayout.Button("Stress Test: Drop +50 Coins", _buttonStyle, GUILayout.Height(34)))
            {
                payoutShooter?.EnqueuePayout(50);
            }

            if (GUILayout.Button("Refill Player +200 Coins", _buttonStyle, GUILayout.Height(34)))
            {
                sessionState?.AddDebugCoins(200);
            }

            GUILayout.EndArea();
        }
    }
}
