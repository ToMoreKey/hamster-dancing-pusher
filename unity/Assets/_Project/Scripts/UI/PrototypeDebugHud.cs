using HamsterPusher.Core;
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

        private static Rect _leftPanelRect;
        private static Rect _rightPanelRect;

        private float _fpsTimer;
        private int _fpsFrames;
        private float _currentFps = 60f;

        private GUIStyle _boxStyle;
        private GUIStyle _headerStyle;
        private GUIStyle _labelStyle;
        private GUIStyle _buttonStyle;

        public static bool IsScreenPointOverHud(Vector2 screenPoint)
        {
            // Screen座標 (左下原点) → OnGUI座標 (左上原点) へ変換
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
            int fontSize = Mathf.RoundToInt(18f * scale);

            _boxStyle = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(12, 12, 10, 10)
            };

            _headerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(20f * scale),
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(1f, 0.9f, 0.35f) }
            };

            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = fontSize,
                normal = { textColor = Color.white }
            };

            _buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = Mathf.RoundToInt(16f * scale),
                fontStyle = FontStyle.Bold
            };
        }

        private void OnGUI()
        {
            EnsureStyles();

            float margin = 16f;
            float panelW = Mathf.Clamp(Screen.width * 0.22f, 240f, 360f);
            float leftH = Mathf.Clamp(Screen.height * 0.36f, 210f, 300f);
            float rightH = Mathf.Clamp(Screen.height * 0.62f, 360f, 520f);

            _leftPanelRect = new Rect(margin, margin, panelW, leftH);
            _rightPanelRect = new Rect(Screen.width - panelW - margin, margin, panelW, rightH);

            DrawLeftPanel(_leftPanelRect);
            DrawRightPanel(_rightPanelRect);

            // 画面下部の操作ガイド
            float guideW = Mathf.Min(Screen.width * 0.52f, 640f);
            float guideH = 38f;
            Rect guideRect = new Rect((Screen.width - guideW) * 0.5f, Screen.height - guideH - 12f, guideW, guideH);
            GUI.Box(guideRect, "画面中央をタップ/長押しでコイン投入・左右スワイプで照準 (PC: Space連射)", _boxStyle);
        }

        private void DrawLeftPanel(Rect rect)
        {
            GUILayout.BeginArea(rect, _boxStyle);
            GUILayout.Label("HAMSTER DANCING PUSHER (M1)", _headerStyle);
            GUILayout.Space(6);

            if (sessionState != null)
            {
                GUILayout.Label($"PROGRESSIVE JP: {Mathf.FloorToInt(sessionState.ProgressiveJp):N0}", _labelStyle);
                GUILayout.Label($"STOCK: {sessionState.LotteryStock} / {sessionState.MaxLotteryStock}", _labelStyle);
                GUILayout.Label($"CHUCKER HITS: {sessionState.TotalChuckerHits}", _labelStyle);
                GUILayout.Space(8);

                if (GUILayout.Button("Consume 1 Stock (+20 Payout)", _buttonStyle, GUILayout.Height(36)))
                {
                    if (sessionState.TryConsumeLotteryStock() && payoutShooter != null)
                    {
                        payoutShooter.EnqueuePayout(20);
                    }
                }
            }

            GUILayout.EndArea();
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
