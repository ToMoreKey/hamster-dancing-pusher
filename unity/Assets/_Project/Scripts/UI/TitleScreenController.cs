using System.Collections.Generic;
using HamsterPusher.Audio;
using HamsterPusher.Core;
using HamsterPusher.Lottery;
using UnityEngine;

namespace HamsterPusher.UI
{
    /// <summary>
    /// 起動直後に専用のかわいいタイトル画面を表示し、ゲーム本編（プッシャー・物理・抽選）を完全停止。
    /// TAP TO START でフェードアウトして初めてゲームが開始されるタイトルコントローラー。
    /// </summary>
    public class TitleScreenController : MonoBehaviour
    {
        private const float VirtualHeight = 720f;
        private const float FadeDuration = 0.35f;

        [Header("References")]
        [SerializeField] private GameSessionState sessionState;
        [SerializeField] private ProceduralAudioManager audioManager;
        [SerializeField] private SaveDataManager saveDataManager;
        [SerializeField] private VisualSettingsManager visualSettingsManager;
        [SerializeField] private DanceGalleryManager danceGalleryManager;
        [SerializeField] private JpcRushController jpcRushController;
        [SerializeField] private Camera mainCamera;

        // モニターを画面中央・上寄りに大きく映し、下部スリムドックと一切被らないズーム位置
        private static readonly Vector3 GalleryCamOffset = new Vector3(0f, -1.65f, 7.55f);
        private const float GalleryCamPitchOffset = -23.5f;

        [Header("Title Visual Assets")]
        [Tooltip("Assets/_Project/Art/Sprites/UI/title_logo.png を配置すると自動でロゴ画像表示に切替")]
        [SerializeField] private Texture2D titleLogoTexture;
        [SerializeField] private Texture2D leftHamsterTexture;
        [SerializeField] private Texture2D rightHamsterTexture;

        public static bool IsTitleScreenOpen { get; private set; }
        public static bool IsGalleryOpen { get; private set; }
        public bool IsTitleActive { get; private set; } = true;

        private float _fadeAlpha = 1f;
        private bool _isFadingOut;
        private bool _isGalleryOpen;
        private bool _isHowToOpen;
        private float _quitConfirmTimer;
        private Vector2 _howToScroll;
        private int _selectedGalleryIndex = 0;
        private string _galleryPreviewLabel = "下のボタンからポーズを選んで鑑賞できます♪";

        private Vector3 _defaultCamPos;
        private Quaternion _defaultCamRot;
        private bool _camCached;
        private float _galleryCamBlend;

        // Procedurally generated cute UI textures (zero external dependencies)
        private Texture2D _bgGradientTex;
        private Texture2D _dotTex;
        private Texture2D _starTex;
        private Texture2D _shadowOvalTex;
        private Texture2D _logoBoardTex;
        private Texture2D _topRibbonTex;
        private Texture2D _subRibbonTex;
        private Texture2D _startBtnNormalTex;
        private Texture2D _startBtnHoverTex;
        private Texture2D _recordBadgeTex;
        private Texture2D _smallBtnTex;
        private Texture2D _modeActiveTex;
        private Texture2D _modeInactiveTex;
        private readonly List<Texture2D> _generatedTextures = new List<Texture2D>();

        // Styles
        private GUIStyle _titleMainStyle;
        private GUIStyle _titleOutlineStyle;
        private GUIStyle _topRibbonStyle;
        private GUIStyle _subRibbonStyle;
        private GUIStyle _recordStyle;
        private GUIStyle _startBtnStyle;
        private GUIStyle _smallBtnStyle;
        private GUIStyle _modeActiveBtnStyle;
        private GUIStyle _modeInactiveBtnStyle;
        private GUIStyle _modeLabelStyle;
        private GUIStyle _galleryHeaderStyle;
        private GUIStyle _galleryRowTitleStyle;
        private GUIStyle _galleryRowSubStyle;
        private GUIStyle _howToTitleStyle;
        private GUIStyle _howToBodyStyle;
        private GUIStyle _sparkleTextStyle;
        private bool _stylesReady;

        private struct SparkleParticle
        {
            public float XNorm;
            public float YOffset;
            public float Speed;
            public float Size;
            public float Phase;
            public Color Tint;
            public bool IsNote;
        }

        private SparkleParticle[] _sparkles;

        private void Awake()
        {
            IsTitleActive = true;
            IsTitleScreenOpen = true;
            IsGalleryOpen = false;
            _isGalleryOpen = false;
            _fadeAlpha = 1f;
            _isFadingOut = false;

            CacheCamera();

            // タイトル画面表示中はゲーム本編（プッシャー・物理・抽選）を完全停止
            Time.timeScale = 0f;
            InitSparkles();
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

        private void OnDestroy()
        {
            IsTitleScreenOpen = false;
            IsGalleryOpen = false;
            if (_camCached && mainCamera != null)
            {
                mainCamera.transform.position = _defaultCamPos;
                mainCamera.transform.rotation = _defaultCamRot;
            }
            if (Time.timeScale == 0f)
            {
                Time.timeScale = 1f;
            }

            for (int i = 0; i < _generatedTextures.Count; i++)
            {
                if (_generatedTextures[i] != null)
                {
                    Destroy(_generatedTextures[i]);
                }
            }
            _generatedTextures.Clear();
        }

        private void OnApplicationQuit()
        {
            Time.timeScale = 1f;
        }

        public void StartGame()
        {
            if (!IsTitleActive || _isFadingOut) return;
            CloseGallery();
            _isHowToOpen = false;
            _isFadingOut = true;
            IsTitleScreenOpen = false;
            Time.timeScale = 1f;
            audioManager?.PlayBigWin();
        }

        public void ReturnToTitle()
        {
            if (jpcRushController != null && jpcRushController.IsRushActive) return;
            CloseGallery();
            _isHowToOpen = false;
            CacheCamera();
            IsTitleActive = true;
            IsTitleScreenOpen = true;
            _isFadingOut = false;
            _fadeAlpha = 1f;
            Time.timeScale = 0f;
            audioManager?.PlayChuckerHit();
        }

        private void OpenGallery()
        {
            CacheCamera();
            _isGalleryOpen = true;
            IsGalleryOpen = true;
            _selectedGalleryIndex = 0;
            _galleryPreviewLabel = "通常待機";
            audioManager?.PlayChuckerHit();
        }

        private void CloseGallery()
        {
            if (!_isGalleryOpen) return;
            _isGalleryOpen = false;
            IsGalleryOpen = false;
            if (danceGalleryManager == null) danceGalleryManager = FindFirstObjectByType<DanceGalleryManager>();
            danceGalleryManager?.StopPreview();
            if (_camCached && mainCamera != null)
            {
                mainCamera.transform.position = _defaultCamPos;
                mainCamera.transform.rotation = _defaultCamRot;
            }
            _galleryCamBlend = 0f;
        }

        private void Update()
        {
            if (_quitConfirmTimer > 0f)
            {
                _quitConfirmTimer = Mathf.Max(0f, _quitConfirmTimer - Time.unscaledDeltaTime);
            }

            if (_isFadingOut)
            {
                _fadeAlpha = Mathf.MoveTowards(_fadeAlpha, 0f, Time.unscaledDeltaTime / FadeDuration);
                if (_fadeAlpha <= 0.001f)
                {
                    _fadeAlpha = 0f;
                    _isFadingOut = false;
                    IsTitleActive = false;
                }
            }
            else if (IsTitleActive)
            {
                // タイトル画面中（ギャラリー含む）は常にゲーム本編を一時停止に保つ
                if (Time.timeScale != 0f)
                {
                    Time.timeScale = 0f;
                }

                // ギャラリー鑑賞中はカメラを大型モニター正面へズームアップ
                CacheCamera();
                if (_camCached && mainCamera != null)
                {
                    float target = _isGalleryOpen ? 1f : 0f;
                    if (_galleryCamBlend > 0.0001f || target > 0f)
                    {
                        _galleryCamBlend = Mathf.MoveTowards(_galleryCamBlend, target, Time.unscaledDeltaTime * 3.0f);
                        float smooth = Mathf.SmoothStep(0f, 1f, _galleryCamBlend);
                        Vector3 zPos = _defaultCamPos + GalleryCamOffset;
                        Quaternion zRot = _defaultCamRot * Quaternion.Euler(GalleryCamPitchOffset, 0f, 0f);
                        mainCamera.transform.position = Vector3.Lerp(_defaultCamPos, zPos, smooth);
                        mainCamera.transform.rotation = Quaternion.Slerp(_defaultCamRot, zRot, smooth);
                    }
                }
            }
        }

        private void InitSparkles()
        {
            _sparkles = new SparkleParticle[22];
            Color[] palette =
            {
                new Color(1.00f, 0.86f, 0.25f, 0.90f), // sunflower gold
                new Color(1.00f, 0.62f, 0.74f, 0.85f), // pastel pink
                new Color(0.55f, 0.88f, 1.00f, 0.82f), // sky mint
                new Color(1.00f, 0.96f, 0.76f, 0.92f)  // warm cream
            };

            for (int i = 0; i < _sparkles.Length; i++)
            {
                float seed = (i + 1) * 0.3719f;
                _sparkles[i] = new SparkleParticle
                {
                    XNorm = Mathf.Repeat(seed * 2.73f, 0.94f) + 0.03f,
                    YOffset = Mathf.Repeat(seed * 4.19f, 1f),
                    Speed = 0.035f + Mathf.Repeat(seed * 1.91f, 0.055f),
                    Size = 18f + Mathf.Repeat(seed * 3.17f, 22f),
                    Phase = seed * 12f,
                    Tint = palette[i % palette.Length],
                    IsNote = (i % 3 == 0)
                };
            }
        }

        private void EnsureResources()
        {
            if (_stylesReady) return;
            _stylesReady = true;

            // 1. Warm pastel sunflower-cream gradient backdrop
            _bgGradientTex = CreateVerticalGradientTexture(
                new Color(1.00f, 0.95f, 0.76f, 1f), // top: soft sunny cream
                new Color(1.00f, 0.88f, 0.82f, 1f), // mid: pastel peach
                new Color(0.99f, 0.80f, 0.64f, 1f)  // bottom: warm apricot
            );

            // 2. Soft circle dot & 4-point star
            _dotTex = CreateSoftCircleTexture(64, Color.white);
            _starTex = CreateSparkleStarTexture(64);
            _shadowOvalTex = CreateSoftCircleTexture(64, new Color(0.58f, 0.36f, 0.24f, 0.28f));

            // 3. Cute rounded pill/card textures with chocolate-brown outline & glossy highlight
            Color choco = new Color(0.35f, 0.18f, 0.09f, 1f);
            _logoBoardTex = CreateCuteRoundedRectTexture(512, 160, 44, 7,
                new Color(1.00f, 0.99f, 0.93f, 0.98f),
                new Color(1.00f, 0.93f, 0.72f, 0.98f),
                choco, true);

            _topRibbonTex = CreateCuteRoundedRectTexture(320, 44, 20, 4,
                new Color(1.00f, 0.84f, 0.24f, 1f),
                new Color(0.98f, 0.68f, 0.16f, 1f),
                choco, true);

            _subRibbonTex = CreateCuteRoundedRectTexture(360, 44, 20, 4,
                new Color(1.00f, 0.60f, 0.74f, 1f),
                new Color(0.95f, 0.44f, 0.62f, 1f),
                choco, true);

            _startBtnNormalTex = CreateCuteRoundedRectTexture(420, 82, 40, 6,
                new Color(1.00f, 0.76f, 0.20f, 1f),
                new Color(0.97f, 0.49f, 0.16f, 1f),
                choco, true);

            _startBtnHoverTex = CreateCuteRoundedRectTexture(420, 82, 40, 6,
                new Color(1.00f, 0.84f, 0.32f, 1f),
                new Color(1.00f, 0.56f, 0.22f, 1f),
                choco, true);

            _recordBadgeTex = CreateCuteRoundedRectTexture(460, 48, 22, 4,
                new Color(1.00f, 0.99f, 0.95f, 0.95f),
                new Color(1.00f, 0.94f, 0.84f, 0.95f),
                new Color(0.55f, 0.32f, 0.18f, 0.90f), false);

            _smallBtnTex = CreateCuteRoundedRectTexture(128, 44, 20, 4,
                new Color(1.00f, 0.98f, 0.92f, 0.95f),
                new Color(1.00f, 0.90f, 0.74f, 0.95f),
                choco, true);

            _modeActiveTex = CreateCuteRoundedRectTexture(200, 46, 22, 4,
                new Color(1.00f, 0.62f, 0.76f, 1f),
                new Color(0.95f, 0.42f, 0.60f, 1f),
                choco, true);

            _modeInactiveTex = CreateCuteRoundedRectTexture(200, 46, 22, 4,
                new Color(1.00f, 0.99f, 0.95f, 0.94f),
                new Color(1.00f, 0.93f, 0.80f, 0.94f),
                new Color(0.55f, 0.32f, 0.18f, 0.85f), false);

            // 4. Styles
            _titleMainStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 40,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(1.00f, 0.62f, 0.12f) }
            };

            _titleOutlineStyle = new GUIStyle(_titleMainStyle)
            {
                normal = { textColor = choco }
            };

            _topRibbonStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = choco }
            };

            _subRibbonStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white }
            };

            _recordStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 17,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = choco }
            };

            _startBtnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 26,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { background = _startBtnNormalTex, textColor = Color.white },
                hover = { background = _startBtnHoverTex, textColor = Color.white },
                active = { background = _startBtnHoverTex, textColor = new Color(1f, 0.97f, 0.82f) },
                padding = new RectOffset(0, 0, 0, 2)
            };

            _smallBtnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { background = _smallBtnTex, textColor = choco },
                hover = { background = _smallBtnTex, textColor = choco },
                active = { background = _smallBtnTex, textColor = choco }
            };

            _modeActiveBtnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 17,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { background = _modeActiveTex, textColor = Color.white },
                hover = { background = _modeActiveTex, textColor = Color.white },
                active = { background = _modeActiveTex, textColor = Color.white }
            };

            _modeInactiveBtnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { background = _modeInactiveTex, textColor = choco },
                hover = { background = _modeInactiveTex, textColor = choco },
                active = { background = _modeInactiveTex, textColor = choco }
            };

            _modeLabelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = choco }
            };

            _galleryHeaderStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 20,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = choco }
            };

            _galleryRowTitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                normal = { textColor = choco }
            };

            _galleryRowSubStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                normal = { textColor = new Color(0.42f, 0.25f, 0.14f) }
            };

            _howToTitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.84f, 0.34f, 0.08f) }
            };

            _howToBodyStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                wordWrap = true,
                normal = { textColor = choco }
            };

            _sparkleTextStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 24,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white }
            };
        }

        private void OnGUI()
        {
            if (!IsTitleActive && _fadeAlpha <= 0.001f) return;
            EnsureResources();

            float t = Time.unscaledTime;
            float uiScale = Screen.height / VirtualHeight;
            float vw = Screen.width / uiScale;
            float vh = VirtualHeight;

            Rect safe = Screen.safeArea;
            float safeLeft = Mathf.Max(18f, safe.xMin / uiScale + 10f);
            float safeRight = Mathf.Max(18f, (Screen.width - safe.xMax) / uiScale + 10f);
            float safeTop = Mathf.Max(14f, (Screen.height - safe.yMax) / uiScale + 8f);
            float safeBottom = Mathf.Max(18f, safe.yMin / uiScale + 12f);

            Matrix4x4 prevMatrix = GUI.matrix;
            Color prevColor = GUI.color;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(uiScale, uiScale, 1f));
            GUI.color = new Color(1f, 1f, 1f, _fadeAlpha);

            if (_isGalleryOpen)
            {
                DrawTitleGalleryOverlay(vw, vh, safeLeft, safeTop, safeRight, safeBottom);
                GUI.color = prevColor;
                GUI.matrix = prevMatrix;
                return;
            }

            // 1. Full-screen cute pastel backdrop (completely separates Title from gameplay)
            GUI.DrawTexture(new Rect(0f, 0f, vw, vh), _bgGradientTex, ScaleMode.StretchToFill);

            // Subtle scrolling polka-dot pattern
            DrawPolkaDots(vw, vh, t);

            // Decorative top & bottom scalloped pastel ribbon bands
            DrawDecorBands(vw, vh, t);

            // Floating sparkles & musical notes
            DrawSparkles(vw, vh, t);

            if (_isHowToOpen)
            {
                DrawHowToPlayOverlay(vw, vh, safeLeft, safeTop, safeRight, safeBottom);
                GUI.color = prevColor;
                GUI.matrix = prevMatrix;
                return;
            }

            if (saveDataManager != null && saveDataManager.PendingDailyBonusCoins > 0)
            {
                DrawDailyBonusOverlay(vw, vh);
                GUI.color = prevColor;
                GUI.matrix = prevMatrix;
                return;
            }

            // 2. Cute dancing hamsters on left & right sides
            DrawDancingHamsters(vw, vh, t);

            // 3. Cute Title Logo Banner (top-center, gently floating)
            float bobY = Mathf.Sin(t * 2.4f) * 6f;
            float logoBoxW = Mathf.Min(vw - 90f, 760f);
            float logoBoxH = titleLogoTexture != null ? 240f : 176f;
            Rect logoRect = new Rect((vw - logoBoxW) * 0.5f, safeTop + 56f + bobY, logoBoxW, logoBoxH);

            if (titleLogoTexture != null)
            {
                GUI.DrawTexture(logoRect, titleLogoTexture, ScaleMode.ScaleToFit, true);
            }
            else
            {
                DrawCuteLogoBanner(logoRect);
            }

            // 4. Top-left "How to Play" & "Quit" buttons + Top-right Gallery, BGM, SE buttons
            if (GUI.Button(new Rect(safeLeft, safeTop + 6f, 148f, 38f), "？ あそびかた", _smallBtnStyle))
            {
                _isHowToOpen = true;
                _quitConfirmTimer = 0f;
                _howToScroll = Vector2.zero;
                audioManager?.PlayChuckerHit();
            }

            string quitTitleLabel = _quitConfirmTimer > 0f ? "本当に終了？" : "× 終了";
            GUIStyle quitTitleStyle = _quitConfirmTimer > 0f ? _modeActiveBtnStyle : _smallBtnStyle;
            if (GUI.Button(new Rect(safeLeft + 156f, safeTop + 6f, 128f, 38f), quitTitleLabel, quitTitleStyle))
            {
                if (_quitConfirmTimer > 0f)
                {
                    _quitConfirmTimer = 0f;
                    saveDataManager?.Save();
                    Time.timeScale = 1f;
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
#else
                    Application.Quit();
#endif
                }
                else
                {
                    _quitConfirmTimer = 3.0f;
                    audioManager?.PlayChuckerHit();
                }
            }

            if (danceGalleryManager == null) danceGalleryManager = FindFirstObjectByType<DanceGalleryManager>();
            if (danceGalleryManager != null)
            {
                string galBtnLabel = $"★ ギャラリー ({danceGalleryManager.UnlockedCount}/{danceGalleryManager.TotalCount})";
                if (GUI.Button(new Rect(vw - safeRight - 394f, safeTop + 6f, 160f, 38f), galBtnLabel, _smallBtnStyle))
                {
                    OpenGallery();
                }
            }

            if (audioManager != null)
            {
                string seLabel = audioManager.IsMuted ? "♪ SE: OFF" : "♪ SE: ON";
                if (GUI.Button(new Rect(vw - safeRight - 108f, safeTop + 6f, 108f, 38f), seLabel, _smallBtnStyle))
                {
                    audioManager.ToggleMute();
                    saveDataManager?.Save();
                }

                string bgmLabel = audioManager.IsBgmMuted ? "♫ BGM: OFF" : "♫ BGM: ON";
                if (GUI.Button(new Rect(vw - safeRight - 226f, safeTop + 6f, 112f, 38f), bgmLabel, _smallBtnStyle))
                {
                    audioManager.ToggleBgmMute();
                    saveDataManager?.Save();
                }
            }

            // 5. Bottom mode selector, record badge & puffy pill TAP TO START button
            if (visualSettingsManager == null)
            {
                visualSettingsManager = FindFirstObjectByType<VisualSettingsManager>();
            }

            float btnBaseW = 410f;
            float btnBaseH = 74f;
            float pulse = 1f + Mathf.Sin(t * 4.4f) * 0.035f;
            float btnW = btnBaseW * pulse;
            float btnH = btnBaseH * pulse;
            float btnCenterY = vh - safeBottom - 62f;

            // Hamster Visual Mode Toggle (Video vs Illustration)
            if (visualSettingsManager != null)
            {
                bool isIllust = visualSettingsManager.UseIllustrationHamster;
                float toggleW = 190f;
                float toggleH = 44f;
                float gap = 14f;
                float pairW = toggleW * 2f + gap;
                float pairX = (vw - pairW) * 0.5f;
                float pairY = btnCenterY - 156f;

                GUI.Label(new Rect((vw - 360f) * 0.5f, pairY - 24f, 360f, 22f), "ハムスター表示スタイル", _modeLabelStyle);

                string videoLabel = !isIllust ? "★ 動画モード" : "動画モード";
                string illustLabel = isIllust ? "★ イラストモード" : "イラストモード";

                if (GUI.Button(new Rect(pairX, pairY, toggleW, toggleH), videoLabel, !isIllust ? _modeActiveBtnStyle : _modeInactiveBtnStyle))
                {
                    if (isIllust)
                    {
                        visualSettingsManager.SetUseIllustrationHamster(false);
                        audioManager?.PlayChuckerHit();
                        saveDataManager?.Save();
                    }
                }

                if (GUI.Button(new Rect(pairX + toggleW + gap, pairY, toggleW, toggleH), illustLabel, isIllust ? _modeActiveBtnStyle : _modeInactiveBtnStyle))
                {
                    if (!isIllust)
                    {
                        visualSettingsManager.SetUseIllustrationHamster(true);
                        audioManager?.PlayChuckerHit();
                        saveDataManager?.Save();
                    }
                }
            }

            if (sessionState != null)
            {
                float recW = Mathf.Min(vw - 80f, 470f);
                Rect recRect = new Rect((vw - recW) * 0.5f, btnCenterY - 96f, recW, 40f);
                GUI.DrawTexture(recRect, _recordBadgeTex, ScaleMode.StretchToFill);
                GUI.Label(recRect, $"コイン: {sessionState.PlayerCoins:N0}枚   ★   最高ラッシュ: {sessionState.BestRushStreak}連", _recordStyle);
            }

            Rect startRect = new Rect((vw - btnW) * 0.5f, btnCenterY - btnH * 0.5f, btnW, btnH);
            // Soft drop shadow under start button
            Color savedCol = GUI.color;
            GUI.color = new Color(0.35f, 0.16f, 0.06f, 0.28f * _fadeAlpha);
            GUI.DrawTexture(new Rect(startRect.x + 2f, startRect.y + 7f, startRect.width, startRect.height), _startBtnNormalTex, ScaleMode.StretchToFill);
            GUI.color = savedCol;

            if (GUI.Button(startRect, "▶   TAP TO START", _startBtnStyle))
            {
                StartGame();
            }

            // Bottom-right version badge for easy APK version verification on device
            Rect verRect = new Rect(vw - safeRight - 130f, vh - safeBottom - 24f, 130f, 24f);
            GUI.Label(verRect, $"v{Application.version}", _galleryRowSubStyle);

            GUI.color = prevColor;
            GUI.matrix = prevMatrix;
        }

        private void DrawHowToPlayOverlay(float vw, float vh, float safeLeft, float safeTop, float safeRight, float safeBottom)
        {
            float panelW = Mathf.Min(vw - safeLeft - safeRight - 40f, 840f);
            float panelH = Mathf.Min(vh - safeTop - safeBottom - 40f, 560f);
            Rect panelRect = new Rect((vw - panelW) * 0.5f, (vh - panelH) * 0.5f, panelW, panelH);

            // Soft shadow
            Color prev = GUI.color;
            GUI.color = new Color(0.45f, 0.22f, 0.08f, 0.24f * _fadeAlpha);
            GUI.DrawTexture(new Rect(panelRect.x + 5f, panelRect.y + 9f, panelRect.width, panelRect.height), _logoBoardTex, ScaleMode.StretchToFill);
            GUI.color = prev;

            GUI.DrawTexture(panelRect, _logoBoardTex, ScaleMode.StretchToFill);

            Rect inner = new Rect(panelRect.x + 28f, panelRect.y + 20f, panelRect.width - 56f, panelRect.height - 40f);
            GUILayout.BeginArea(inner);

            GUILayout.BeginHorizontal();
            GUILayout.Label("★ あそびかた（ハムスター・ダンシング・プッシャー）", _galleryHeaderStyle);
            if (GUILayout.Button("閉じる ×", _smallBtnStyle, GUILayout.Width(108), GUILayout.Height(36)))
            {
                _isHowToOpen = false;
                audioManager?.PlayChuckerHit();
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(8);
            _howToScroll = GUILayout.BeginScrollView(_howToScroll);

            DrawHowToSection("1. きほん操作（コイン投入）",
                "画面中央をタップまたは長押しすると、左右にスイングする投入口からコインが落ちます！タイミングよく落として、手前のコインを押し出そう！");

            DrawHowToSection("2. ハムダンス抽選（ツインチャッカー）",
                "手前エッジの下にある光る2つのチャッカーにコインが落ちると、保留（最大5個）が貯まってハムスターがダンス開始！\n種の色は【白 → 青 → 赤 → 虹】の順に期待度アップ！ダンス途中の「保留昇格」もあるよ！");

            DrawHowToSection("3. 赤い「10」コイン ＆ コインタワー",
                "表面に「10」と刻まれた赤いコインは【1枚＝10枚分】の高額メダル！手前に落とすと一気に+10枚ゲット！\n中当たり・大当たりやボール道中ボーナスで、てっぺんに赤いコインが乗った10段コインタワーが出現します！");

            DrawHowToSection("4. 緑のボール ＆ 収穫ラッシュ（JPC）",
                "緑のボールを手前に落とすとボーナスコイン＋ゲージが貯まります（横に落ちても奥から戻ってくるので安心！）。\n3個目・5個目で道中ボーナス（コインタワー等）が発生し、【7個】集めると保留に関係なく即「ひまわりの種・収穫ラッシュ」へ突入！5連達成でプログレッシブJP獲得！");

            DrawHowToSection("5. なかよしランク・ショップ・ミッション・ギャラリー",
                "・なかよしランク：遊ぶほどランクUP！自然回復上限やJP初期値がどんどん増えます！\n・ケージショップ：回し車や宝箱を置くと、ボール出現UPやJP加算UPのボーナス付き！\n・ミッション＆ギャラリー：報酬コインを集めたり、解放したポーズを動画／イラスト両方で鑑賞できます♪");

            GUILayout.EndScrollView();

            GUILayout.Space(8);
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("わかった！閉じる", _modeActiveBtnStyle, GUILayout.Width(220), GUILayout.Height(42)))
            {
                _isHowToOpen = false;
                audioManager?.PlayChuckerHit();
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            GUILayout.EndArea();
        }

        private void DrawDailyBonusOverlay(float vw, float vh)
        {
            float w = Mathf.Min(vw - 80f, 520f);
            float h = 270f;
            Rect r = new Rect((vw - w) * 0.5f, (vh - h) * 0.5f, w, h);

            Color prev = GUI.color;
            GUI.color = new Color(0.45f, 0.22f, 0.08f, 0.28f * _fadeAlpha);
            GUI.DrawTexture(new Rect(r.x + 5f, r.y + 9f, r.width, r.height), _logoBoardTex, ScaleMode.StretchToFill);
            GUI.color = prev;

            GUI.DrawTexture(r, _logoBoardTex, ScaleMode.StretchToFill);

            float ribW = 340f;
            Rect ribR = new Rect(r.x + (w - ribW) * 0.5f, r.y - 18f, ribW, 38f);
            GUI.DrawTexture(ribR, _topRibbonTex, ScaleMode.StretchToFill);
            GUI.Label(ribR, "★  デイリーログインボーナス  ★", _topRibbonStyle);

            Rect bodyR = new Rect(r.x + 24f, r.y + 38f, w - 48f, 128f);
            string msg = $"おかえりなさい！（連続 {saveDataManager.CurrentLoginStreak} 日目）\n\n"
                       + $"今日のひまわりの種ボーナス\n"
                       + $"+{saveDataManager.PendingDailyBonusCoins:N0} コインをプレゼント！";
            GUI.Label(bodyR, msg, _recordStyle);

            Rect okR = new Rect(r.x + (w - 230f) * 0.5f, r.y + h - 72f, 230f, 48f);
            if (GUI.Button(okR, "★ うけとる！", _modeActiveBtnStyle))
            {
                saveDataManager.ConsumeDailyBonusNotice();
                audioManager?.PlayBigWin();
            }
        }

        private void DrawHowToSection(string title, string body)
        {
            GUILayout.Label(title, _howToTitleStyle);
            GUILayout.Label(body, _howToBodyStyle);
            GUILayout.Space(10);
        }

        private void DrawTitleGalleryOverlay(float vw, float vh, float safeLeft, float safeTop, float safeRight, float safeBottom)
        {
            if (danceGalleryManager == null) danceGalleryManager = FindFirstObjectByType<DanceGalleryManager>();
            if (visualSettingsManager == null) visualSettingsManager = FindFirstObjectByType<VisualSettingsManager>();

            // Top-left compact title badge
            if (danceGalleryManager != null)
            {
                Rect badgeRect = new Rect(safeLeft, safeTop + 6f, 380f, 38f);
                GUI.DrawTexture(badgeRect, _recordBadgeTex, ScaleMode.StretchToFill);
                GUI.Label(badgeRect, $"★ ギャラリー ({danceGalleryManager.UnlockedCount}/{danceGalleryManager.TotalCount})  {_galleryPreviewLabel}", _recordStyle);
            }

            // Top-right controls (Display Mode toggle & Return to Title)
            if (GUI.Button(new Rect(vw - safeRight - 146f, safeTop + 6f, 146f, 40f), "← タイトルへ戻る", _smallBtnStyle))
            {
                CloseGallery();
                audioManager?.PlayChuckerHit();
                return;
            }

            if (visualSettingsManager != null)
            {
                bool isIllust = visualSettingsManager.UseIllustrationHamster;
                string modeLabel = isIllust ? "表示: イラスト" : "表示: 動画";
                if (GUI.Button(new Rect(vw - safeRight - 294f, safeTop + 6f, 140f, 40f), modeLabel, _modeActiveBtnStyle))
                {
                    visualSettingsManager.ToggleHamsterVisualMode();
                    audioManager?.PlayChuckerHit();
                    saveDataManager?.Save();
                }
            }

            if (danceGalleryManager == null) return;

            // Slim bottom-center dock (7 horizontal pose buttons, easy to tap with both thumbs, zero overlap with monitor!)
            float dockW = Mathf.Min(vw - safeLeft - safeRight - 20f, 940f);
            float dockH = 92f;
            Rect dockRect = new Rect((vw - dockW) * 0.5f, vh - safeBottom - dockH, dockW, dockH);

            GUI.DrawTexture(dockRect, _logoBoardTex, ScaleMode.StretchToFill);

            var entries = danceGalleryManager.Entries;
            string[] shortLabels = { "待機", "ダンス", "小当たり", "中当たり", "大当たり", "ハズレ", "JPC" };
            int count = entries.Count;
            float padX = 18f;
            float gap = 8f;
            float btnW = (dockW - padX * 2f - gap * (count - 1)) / Mathf.Max(1, count);
            float btnH = 48f;
            float btnY = dockRect.y + (dockH - btnH) * 0.5f;

            for (int i = 0; i < count; i++)
            {
                var entry = entries[i];
                bool unlocked = danceGalleryManager.IsUnlocked(entry.Id);
                bool selected = unlocked && _selectedGalleryIndex == i;
                string shortName = i < shortLabels.Length ? shortLabels[i] : entry.DisplayName;
                string btnText = unlocked ? (selected ? $"★ {shortName}" : shortName) : "？？？";

                Rect btnRect = new Rect(dockRect.x + padX + i * (btnW + gap), btnY, btnW, btnH);
                GUI.enabled = unlocked;
                if (GUI.Button(btnRect, btnText, selected ? _modeActiveBtnStyle : _modeInactiveBtnStyle))
                {
                    _selectedGalleryIndex = i;
                    danceGalleryManager.PreviewPose(entry.ActorState);
                    audioManager?.PlayChuckerHit();
                    _galleryPreviewLabel = entry.DisplayName;
                }
                GUI.enabled = true;
            }
        }

        private void DrawPolkaDots(float vw, float vh, float t)
        {
            Color prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.30f * _fadeAlpha);
            float spacing = 92f;
            float driftX = Mathf.Repeat(t * 14f, spacing);
            float driftY = Mathf.Repeat(t * 9f, spacing);

            for (float y = -spacing; y < vh + spacing; y += spacing)
            {
                int row = Mathf.RoundToInt(y / spacing);
                float rowOffset = (row % 2 == 0) ? 0f : spacing * 0.5f;
                for (float x = -spacing; x < vw + spacing; x += spacing)
                {
                    float px = x + rowOffset + driftX;
                    float py = y + driftY;
                    GUI.DrawTexture(new Rect(px, py, 22f, 22f), _dotTex);
                }
            }
            GUI.color = prev;
        }

        private void DrawDecorBands(float vw, float vh, float t)
        {
            Color prev = GUI.color;
            // Top & bottom warm cream scalloped circles
            GUI.color = new Color(1f, 0.99f, 0.94f, 0.72f * _fadeAlpha);
            float r = 46f;
            float shift = Mathf.Repeat(t * 18f, r);
            for (float x = -r; x < vw + r; x += r)
            {
                GUI.DrawTexture(new Rect(x - shift, -22f, r + 6f, r), _dotTex);
                GUI.DrawTexture(new Rect(x + shift - r, vh - 24f, r + 6f, r), _dotTex);
            }
            GUI.color = prev;
        }

        private void DrawSparkles(float vw, float vh, float t)
        {
            if (_sparkles == null) return;
            Color prev = GUI.color;
            for (int i = 0; i < _sparkles.Length; i++)
            {
                var p = _sparkles[i];
                float yNorm = 1f - Mathf.Repeat(p.YOffset + t * p.Speed, 1.15f) + 0.05f;
                float x = p.XNorm * vw + Mathf.Sin(t * 1.8f + p.Phase) * 18f;
                float y = yNorm * vh;
                float twinkle = 0.55f + 0.45f * Mathf.Sin(t * 4.2f + p.Phase);
                float sz = p.Size * (0.85f + 0.25f * twinkle);

                Color c = p.Tint;
                c.a *= twinkle * _fadeAlpha;
                GUI.color = c;

                if (p.IsNote)
                {
                    _sparkleTextStyle.fontSize = Mathf.RoundToInt(sz);
                    GUI.Label(new Rect(x - sz, y - sz, sz * 2f, sz * 2f), (i % 2 == 0) ? "♪" : "♫", _sparkleTextStyle);
                }
                else
                {
                    GUI.DrawTexture(new Rect(x - sz * 0.5f, y - sz * 0.5f, sz, sz), _starTex);
                }
            }
            GUI.color = prev;
        }

        private void DrawDancingHamsters(float vw, float vh, float t)
        {
            float hamSize = Mathf.Clamp(vh * 0.36f, 200f, 275f);
            float baseY = vh * 0.57f - hamSize * 0.35f;
            float sideOffset = Mathf.Min(vw * 0.32f, 390f);

            if (leftHamsterTexture != null)
            {
                float hop = Mathf.Abs(Mathf.Sin(t * 5.2f)) * 20f;
                float tilt = Mathf.Sin(t * 5.2f) * 7f;
                float cx = vw * 0.5f - sideOffset;
                DrawBouncingHamster(leftHamsterTexture, cx, baseY, hamSize, hop, tilt);
            }

            Texture2D rightTex = rightHamsterTexture != null ? rightHamsterTexture : leftHamsterTexture;
            if (rightTex != null)
            {
                float hop = Mathf.Abs(Mathf.Sin(t * 5.2f + 1.4f)) * 20f;
                float tilt = Mathf.Sin(t * 5.2f + 1.4f) * -7f;
                float cx = vw * 0.5f + sideOffset;
                DrawBouncingHamster(rightTex, cx, baseY, hamSize, hop, tilt);
            }
        }

        private void DrawBouncingHamster(Texture2D tex, float centerX, float topY, float size, float hop, float tiltDeg)
        {
            // Ground shadow oval (shrinks slightly when jumping)
            float shadowScale = 1f - (hop / 90f);
            float sw = size * 0.56f * shadowScale;
            float sh = size * 0.14f * shadowScale;
            GUI.DrawTexture(new Rect(centerX - sw * 0.5f, topY + size * 0.86f, sw, sh), _shadowOvalTex);

            // Rotating & bouncing hamster sprite
            Matrix4x4 prev = GUI.matrix;
            Vector2 pivot = new Vector2(centerX, topY + size * 0.55f - hop);
            GUIUtility.RotateAroundPivot(tiltDeg, pivot);
            Rect r = new Rect(centerX - size * 0.5f, topY - hop, size, size);
            GUI.DrawTexture(r, tex, ScaleMode.ScaleToFit, true);
            GUI.matrix = prev;
        }

        private void DrawCuteLogoBanner(Rect logoRect)
        {
            // Soft drop shadow behind banner
            Color prev = GUI.color;
            GUI.color = new Color(0.45f, 0.22f, 0.08f, 0.22f * _fadeAlpha);
            GUI.DrawTexture(new Rect(logoRect.x + 4f, logoRect.y + 9f, logoRect.width, logoRect.height), _logoBoardTex, ScaleMode.StretchToFill);
            GUI.color = prev;

            // Main rounded cream board
            GUI.DrawTexture(logoRect, _logoBoardTex, ScaleMode.StretchToFill);

            // Top mini golden ribbon
            float topW = 300f;
            Rect topRib = new Rect(logoRect.x + (logoRect.width - topW) * 0.5f, logoRect.y - 18f, topW, 34f);
            GUI.DrawTexture(topRib, _topRibbonTex, ScaleMode.StretchToFill);
            GUI.Label(topRib, "★  SUNFLOWER MEDAL ARCADE  ★", _topRibbonStyle);

            // Main bubbly title text with thick 8-way chocolate-brown outline
            Rect mainRect = new Rect(logoRect.x + 12f, logoRect.y + 24f, logoRect.width - 24f, 88f);
            string titleText = "ハムスター・ダンシング・プッシャー";
            DrawOutlinedText(mainRect, titleText, _titleMainStyle, _titleOutlineStyle, 3f);

            // Bottom pink subtitle ribbon
            float subW = 340f;
            Rect subRib = new Rect(logoRect.x + (logoRect.width - subW) * 0.5f, logoRect.y + logoRect.height - 22f, subW, 36f);
            GUI.DrawTexture(subRib, _subRibbonTex, ScaleMode.StretchToFill);
            GUI.Label(subRib, "♪ HAMSTER DANCING PUSHER ♪", _subRibbonStyle);
        }

        private static void DrawOutlinedText(Rect rect, string text, GUIStyle mainStyle, GUIStyle outlineStyle, float thickness)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    if (dx == 0 && dy == 0) continue;
                    GUI.Label(new Rect(rect.x + dx * thickness, rect.y + dy * thickness, rect.width, rect.height), text, outlineStyle);
                }
            }
            // Extra drop thickness for puffy pop look
            GUI.Label(new Rect(rect.x, rect.y + thickness * 1.6f, rect.width, rect.height), text, outlineStyle);
            GUI.Label(rect, text, mainStyle);
        }

        // --- Procedural Cute Texture Generators (Zero External Dependencies) ---

        private Texture2D RegisterTex(Texture2D tex)
        {
            _generatedTextures.Add(tex);
            return tex;
        }

        private Texture2D CreateVerticalGradientTexture(Color top, Color mid, Color bottom)
        {
            int h = 128;
            var tex = new Texture2D(2, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1); // 0 = bottom, 1 = top
                Color c = v < 0.5f
                    ? Color.Lerp(bottom, mid, v * 2f)
                    : Color.Lerp(mid, top, (v - 0.5f) * 2f);
                tex.SetPixel(0, y, c);
                tex.SetPixel(1, y, c);
            }
            tex.Apply();
            return RegisterTex(tex);
        }

        private Texture2D CreateSoftCircleTexture(int size, Color tint)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((1f - d) * 6f) * tint.a;
                    tex.SetPixel(x, y, new Color(tint.r, tint.g, tint.b, a));
                }
            }
            tex.Apply();
            return RegisterTex(tex);
        }

        private Texture2D CreateSparkleStarTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float ax = Mathf.Abs((x - half) / half);
                    float ay = Mathf.Abs((y - half) / half);
                    // 4-point cute diamond sparkle curve
                    float val = Mathf.Pow(ax, 0.55f) + Mathf.Pow(ay, 0.55f);
                    float a = Mathf.Clamp01((1f - val) * 3.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return RegisterTex(tex);
        }

        private Texture2D CreateCuteRoundedRectTexture(int w, int h, int radius, int border, Color topFill, Color bottomFill, Color borderColor, bool glossy)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float r = Mathf.Min(radius, Mathf.Min(w, h) * 0.5f - 1f);
            float innerR = Mathf.Max(1f, r - border);

            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                Color fillBase = Color.Lerp(bottomFill, topFill, v);
                if (glossy && v > 0.52f)
                {
                    float glossStrength = Mathf.SmoothStep(0.52f, 0.88f, v) * 0.24f;
                    fillBase = Color.Lerp(fillBase, Color.white, glossStrength);
                }

                for (int x = 0; x < w; x++)
                {
                    float distOuter = SignedDistRoundedBox(x + 0.5f, y + 0.5f, w, h, r);
                    if (distOuter > 1f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float outerAlpha = Mathf.Clamp01(1f - distOuter);
                    float distInner = SignedDistRoundedBox(x + 0.5f, y + 0.5f, w - border * 2f, h - border * 2f, innerR, border, border);
                    if (distInner > 0f)
                    {
                        float tBorder = Mathf.Clamp01(distInner);
                        Color c = Color.Lerp(fillBase, borderColor, tBorder);
                        c.a *= outerAlpha;
                        tex.SetPixel(x, y, c);
                    }
                    else
                    {
                        Color c = fillBase;
                        c.a *= outerAlpha;
                        tex.SetPixel(x, y, c);
                    }
                }
            }

            tex.Apply();
            return RegisterTex(tex);
        }

        private static float SignedDistRoundedBox(float px, float py, float w, float h, float r, float ox = 0f, float oy = 0f)
        {
            float cx = ox + w * 0.5f;
            float cy = oy + h * 0.5f;
            float hx = w * 0.5f - r;
            float hy = h * 0.5f - r;
            float dx = Mathf.Abs(px - cx) - hx;
            float dy = Mathf.Abs(py - cy) - hy;
            float outside = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f));
            float inside = Mathf.Min(Mathf.Max(dx, dy), 0f);
            return outside + inside - r;
        }
    }
}
