using HamsterPusher.Audio;
using HamsterPusher.Core;
using HamsterPusher.Lottery;
using UnityEngine;

namespace HamsterPusher.UI
{
    /// <summary>
    /// 起動直後にライブ稼働中の筐体背景の上へタイトル画面を重ね、
    /// TAP TO START でシームレスにプレイへ移行するタイトルコントローラー。
    /// </summary>
    public class TitleScreenController : MonoBehaviour
    {
        private const float VirtualHeight = 720f;

        [Header("References")]
        [SerializeField] private GameSessionState sessionState;
        [SerializeField] private ProceduralAudioManager audioManager;
        [SerializeField] private SaveDataManager saveDataManager;
        [SerializeField] private JpcRushController jpcRushController;
        [SerializeField] private Camera mainCamera;

        [Header("Optional Custom Logo")]
        [Tooltip("Assets/_Project/Art/Sprites/UI/title_logo.png を配置すると自動でロゴ画像表示に切替")]
        [SerializeField] private Texture2D titleLogoTexture;

        [Header("Title Camera Demo Pan")]
        [SerializeField] private float panAmplitudeX = 0.70f;
        [SerializeField] private float panSpeed = 0.45f;
        [SerializeField] private Vector3 titleCameraOffset = new Vector3(0f, 0.35f, -0.85f);

        public static bool IsTitleScreenOpen { get; private set; }
        public bool IsTitleActive { get; private set; } = true;

        private Vector3 _defaultCamPos;
        private Quaternion _defaultCamRot;
        private bool _camCached;
        private float _blend = 1f; // 1 = title view, 0 = gameplay view
        private float _panTime;

        private GUIStyle _dimStyle;
        private GUIStyle _cardStyle;
        private GUIStyle _titleMainStyle;
        private GUIStyle _titleShadowStyle;
        private GUIStyle _titleSubStyle;
        private GUIStyle _recordStyle;
        private GUIStyle _startBtnStyle;
        private GUIStyle _smallBtnStyle;

        private void Awake()
        {
            IsTitleActive = true;
            IsTitleScreenOpen = true;
            _blend = 1f;
            CacheCamera();
        }

        private void OnDestroy()
        {
            IsTitleScreenOpen = false;
        }

        private void CacheCamera()
        {
            if (_camCached) return;
            if (mainCamera == null) mainCamera = Camera.main;
            if (mainCamera != null)
            {
                _defaultCamPos = mainCamera.transform.position;
                _defaultCamRot = mainCamera.transform.rotation;
                _camCached = true;
            }
        }

        public void StartGame()
        {
            if (!IsTitleActive) return;
            IsTitleActive = false;
            IsTitleScreenOpen = false;
            audioManager?.PlayBigWin();
        }

        public void ReturnToTitle()
        {
            if (jpcRushController != null && jpcRushController.IsRushActive) return;
            CacheCamera();
            IsTitleActive = true;
            IsTitleScreenOpen = true;
            audioManager?.PlayChuckerHit();
        }

        private void Update()
        {
            // JPCズーム中はカメラを譲る
            if (jpcRushController != null && jpcRushController.IsRushActive) return;

            CacheCamera();
            if (!_camCached || mainCamera == null) return;

            float targetBlend = IsTitleActive ? 1f : 0f;
            if (!IsTitleActive && _blend <= 0.0001f)
            {
                return; // プレイ中はカメラ制御を完全に手放す
            }

            _blend = Mathf.MoveTowards(_blend, targetBlend, Time.deltaTime * 2.4f);
            _panTime += Time.deltaTime * panSpeed;

            float smooth = Mathf.SmoothStep(0f, 1f, _blend);
            Vector3 panOffset = new Vector3(Mathf.Sin(_panTime) * panAmplitudeX, 0f, 0f);
            Vector3 titlePos = _defaultCamPos + titleCameraOffset + panOffset;
            Quaternion titleRot = _defaultCamRot * Quaternion.Euler(0f, -Mathf.Sin(_panTime) * 3.5f, 0f);

            mainCamera.transform.position = Vector3.Lerp(_defaultCamPos, titlePos, smooth);
            mainCamera.transform.rotation = Quaternion.Slerp(_defaultCamRot, titleRot, smooth);
        }

        private void EnsureStyles()
        {
            if (_dimStyle != null) return;

            _dimStyle = new GUIStyle(GUI.skin.box);

            _cardStyle = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(20, 20, 14, 14)
            };

            _titleMainStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 42,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(1.0f, 0.90f, 0.28f) }
            };

            _titleShadowStyle = new GUIStyle(_titleMainStyle)
            {
                normal = { textColor = new Color(0.18f, 0.08f, 0.02f, 0.95f) }
            };

            _titleSubStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 20,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.88f, 0.95f, 1.0f) }
            };

            _recordStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 17,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white }
            };

            _startBtnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 24,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(1.0f, 0.96f, 0.72f) }
            };

            _smallBtnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold
            };
        }

        private void OnGUI()
        {
            if (!IsTitleActive) return;
            EnsureStyles();

            float uiScale = Screen.height / VirtualHeight;
            float vw = Screen.width / uiScale;
            float vh = VirtualHeight;

            Rect safe = Screen.safeArea;
            float safeRight = Mathf.Max(16f, (Screen.width - safe.xMax) / uiScale + 8f);
            float safeTop = Mathf.Max(14f, (Screen.height - safe.yMax) / uiScale + 8f);
            float safeBottom = Mathf.Max(18f, safe.yMin / uiScale + 12f);

            Matrix4x4 prevMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(uiScale, uiScale, 1f));

            // Top-right sound toggle
            if (audioManager != null)
            {
                string seLabel = audioManager.IsMuted ? "SE: OFF" : "SE: ON";
                if (GUI.Button(new Rect(vw - safeRight - 96f, safeTop, 96f, 34f), seLabel, _smallBtnStyle))
                {
                    audioManager.ToggleMute();
                    saveDataManager?.Save();
                }
            }

            // Title Logo Banner (top-center)
            float logoBoxW = Mathf.Min(vw - 80f, 820f);
            float logoBoxH = titleLogoTexture != null ? 200f : 132f;
            Rect logoRect = new Rect((vw - logoBoxW) * 0.5f, safeTop + 26f, logoBoxW, logoBoxH);

            if (titleLogoTexture != null)
            {
                GUI.DrawTexture(logoRect, titleLogoTexture, ScaleMode.ScaleToFit, true);
            }
            else
            {
                Color prevBg = GUI.backgroundColor;
                GUI.backgroundColor = new Color(0.06f, 0.08f, 0.16f, 0.80f);
                GUI.Box(logoRect, GUIContent.none, _cardStyle);
                GUI.backgroundColor = prevBg;

                Rect mainTitleRect = new Rect(logoRect.x, logoRect.y + 14f, logoRect.width, 64f);
                Rect shadowRect = new Rect(mainTitleRect.x + 3f, mainTitleRect.y + 3f, mainTitleRect.width, mainTitleRect.height);
                GUI.Label(shadowRect, "ハムスター・ダンシング・プッシャー", _titleShadowStyle);
                GUI.Label(mainTitleRect, "ハムスター・ダンシング・プッシャー", _titleMainStyle);

                Rect subRect = new Rect(logoRect.x, logoRect.y + 82f, logoRect.width, 32f);
                GUI.Label(subRect, "HAMSTER DANCING PUSHER", _titleSubStyle);
            }

            // Bottom Start Area (Record badge + pulsing TAP TO START button)
            float startAreaW = 420f;
            float startBtnH = 66f;
            float pulse = 1f + Mathf.Sin(Time.unscaledTime * 4.5f) * 0.035f;
            float btnW = startAreaW * pulse;
            float btnH = startBtnH * pulse;
            float btnY = vh - safeBottom - 92f;

            if (sessionState != null)
            {
                Rect recRect = new Rect((vw - 460f) * 0.5f, btnY - 46f, 460f, 34f);
                Color prevBg = GUI.backgroundColor;
                GUI.backgroundColor = new Color(0.06f, 0.08f, 0.16f, 0.78f);
                GUI.Box(recRect, $"所持コイン: {sessionState.PlayerCoins:N0}枚   /   最高ラッシュ: {sessionState.BestRushStreak}連", _recordStyle);
                GUI.backgroundColor = prevBg;
            }

            Color prevBtnBg = GUI.backgroundColor;
            GUI.backgroundColor = new Color(0.95f, 0.55f, 0.12f, 0.96f);
            Rect startRect = new Rect((vw - btnW) * 0.5f, btnY, btnW, btnH);
            if (GUI.Button(startRect, "▶   TAP TO START", _startBtnStyle))
            {
                StartGame();
            }
            GUI.backgroundColor = prevBtnBg;

            GUI.matrix = prevMatrix;
        }
    }
}
