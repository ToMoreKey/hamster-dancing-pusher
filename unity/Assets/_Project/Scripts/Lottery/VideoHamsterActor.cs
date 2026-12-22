using HamsterPusher.Core;
using HamsterPusher.UI;
using UnityEngine;
using UnityEngine.Video;

namespace HamsterPusher.Lottery
{
    /// <summary>
    /// 筐体奥の「大型液晶モニター」上で .mp4 動画を再生する HamsterActorBase 実装。
    /// 動画が未割り当てのポーズは自動で 2D フォールバックスプライトを表示するハイブリッド構成。
    /// </summary>
    public class VideoHamsterActor : HamsterActorBase
    {
        [Header("Monitor Screen & Video")]
        [SerializeField] private VideoPlayer videoPlayer;
        [SerializeField] private MeshRenderer screenRenderer;
        [SerializeField] private MeshRenderer frameRenderer;
        [SerializeField] private Transform mirrorBallObject;
        [SerializeField] private int renderTextureWidth = 768;
        [SerializeField] private int renderTextureHeight = 432;

        [Header("Video Clips (.mp4 / 未設定ポーズは2Dへ自動フォールバック)")]
        [SerializeField] private VideoClip idleClip;
        [SerializeField] private VideoClip danceClip;
        [SerializeField] private VideoClip smallWinClip;
        [SerializeField] private VideoClip mediumWinClip;
        [SerializeField] private VideoClip bigWinClip;
        [SerializeField] private VideoClip missClip;
        [SerializeField] private VideoClip jpcClip;

        [Header("Fallback 2D Sprites (動画未設定時にモニター内へ表示)")]
        [SerializeField] private Transform fallbackVisualRoot;
        [SerializeField] private SpriteRenderer fallbackRenderer;
        [SerializeField] private Sprite idleSprite;
        [SerializeField] private Sprite danceSprite;
        [SerializeField] private Sprite smallWinSprite;
        [SerializeField] private Sprite mediumWinSprite;
        [SerializeField] private Sprite bigWinSprite;
        [SerializeField] private Sprite missSprite;
        [SerializeField] private Sprite jpcSprite;

        [Header("Screen Colors")]
        [SerializeField] private Color screenVideoTint = Color.white;
        [SerializeField] private Color screenIdleBackdrop = new Color(0.10f, 0.13f, 0.22f, 1f);
        [SerializeField] private Color normalFrameColor = new Color(0.95f, 0.76f, 0.24f, 1f);
        [SerializeField] private Color jpcFrameEmission = new Color(1.0f, 0.85f, 0.25f, 1f) * 2.4f;

        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private RenderTexture _rt;
        private Material _runtimeScreenMat;
        private MaterialPropertyBlock _frameMpb;
        private HamsterActorState _state = HamsterActorState.Idle;
        private float _stateTime;
        private Vector3 _fallbackOriginPos;
        private Quaternion _fallbackOriginRot = Quaternion.identity;
        private Vector3 _fallbackOriginScale = Vector3.one;
        private bool _playingVideo;
        private bool _goldMode;
        private VideoClip _requestedClip;
        private bool _isOneShot;
        private bool _oneShotFinished = true;
        private bool _isPreparing;

        public bool UseIllustrationMode { get; private set; }
        public override bool IsPlayingOneShotClip => _playingVideo && _isOneShot && !_oneShotFinished;
        public override bool HasOneShotClipFinished => !_playingVideo || !_isOneShot || _oneShotFinished;
        public override bool IsPreparingClip => _playingVideo && _isPreparing;

        private void Awake()
        {
            _frameMpb = new MaterialPropertyBlock();
            if (fallbackVisualRoot != null)
            {
                _fallbackOriginPos = fallbackVisualRoot.localPosition;
                if (_fallbackOriginPos.z > -0.08f)
                {
                    _fallbackOriginPos.z = -0.08f;
                    fallbackVisualRoot.localPosition = _fallbackOriginPos;
                }
                _fallbackOriginRot = fallbackVisualRoot.localRotation;
                _fallbackOriginScale = fallbackVisualRoot.localScale;
            }

            InitializeVideoPipeline();
            SetMirrorBallActive(false);
            SetGoldMode(false);
            SetState(HamsterActorState.Idle);
        }

        private void Start()
        {
            var visualSettings = FindFirstObjectByType<VisualSettingsManager>();
            if (visualSettings != null && visualSettings.UseIllustrationHamster != UseIllustrationMode)
            {
                SetIllustrationMode(visualSettings.UseIllustrationHamster);
            }
        }

        public void SetIllustrationMode(bool useIllustration)
        {
            if (UseIllustrationMode == useIllustration) return;
            UseIllustrationMode = useIllustration;
            SetState(_state);
        }

        private void OnDestroy()
        {
            if (videoPlayer != null)
            {
                videoPlayer.prepareCompleted -= OnVideoPrepared;
                videoPlayer.loopPointReached -= OnVideoLoopPointReached;
                videoPlayer.Stop();
                videoPlayer.targetTexture = null;
            }

            if (_rt != null)
            {
                _rt.Release();
                Destroy(_rt);
                _rt = null;
            }

            if (_runtimeScreenMat != null)
            {
                Destroy(_runtimeScreenMat);
                _runtimeScreenMat = null;
            }
        }

        private void InitializeVideoPipeline()
        {
            if (videoPlayer == null)
            {
                videoPlayer = gameObject.GetComponent<VideoPlayer>();
                if (videoPlayer == null) videoPlayer = gameObject.AddComponent<VideoPlayer>();
            }

            _rt = new RenderTexture(renderTextureWidth, renderTextureHeight, 0, RenderTextureFormat.ARGB32)
            {
                name = "HamsterMonitorRT"
            };
            _rt.Create();

            videoPlayer.playOnAwake = false;
            videoPlayer.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
            videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            videoPlayer.targetTexture = _rt;
            videoPlayer.audioOutputMode = VideoAudioOutputMode.None; // ゲーム側SEと干渉させない
            videoPlayer.aspectRatio = VideoAspectRatio.FitOutside;
            videoPlayer.skipOnDrop = true;
            videoPlayer.prepareCompleted -= OnVideoPrepared;
            videoPlayer.prepareCompleted += OnVideoPrepared;
            videoPlayer.loopPointReached -= OnVideoLoopPointReached;
            videoPlayer.loopPointReached += OnVideoLoopPointReached;

            if (screenRenderer != null)
            {
                if (screenRenderer.sharedMaterial != null)
                {
                    _runtimeScreenMat = new Material(screenRenderer.sharedMaterial);
                }
                else
                {
                    Shader unlit = Shader.Find("Universal Render Pipeline/Unlit")
                        ?? Shader.Find("Unlit/Texture")
                        ?? Shader.Find("Sprites/Default")
                        ?? Shader.Find("Universal Render Pipeline/Lit");
                    if (unlit != null)
                    {
                        _runtimeScreenMat = new Material(unlit);
                    }
                }

                if (_runtimeScreenMat != null)
                {
                    screenRenderer.sharedMaterial = _runtimeScreenMat;
                }
            }
        }

        public override void SetState(HamsterActorState newState)
        {
            _state = newState;
            _stateTime = 0f;

            bool isJpc = newState == HamsterActorState.PoseJpc;
            SetMirrorBallActive(isJpc);
            SetGoldMode(isJpc);

            VideoClip clip = GetClipForState(newState);
            if (!UseIllustrationMode && clip != null && videoPlayer != null)
            {
                _playingVideo = true;
                bool loop = ShouldLoop(newState);
                _isOneShot = !loop;
                _oneShotFinished = false;

                if (fallbackVisualRoot != null) fallbackVisualRoot.gameObject.SetActive(false);

                SetScreenTexture(_rt, screenVideoTint);
                videoPlayer.isLooping = loop;

                if (_requestedClip != clip || _isOneShot || (!videoPlayer.isPlaying && !videoPlayer.isPrepared))
                {
                    _requestedClip = clip;
                    _isPreparing = true;
                    videoPlayer.Stop();
                    videoPlayer.clip = clip;
                    videoPlayer.Prepare();
                }
            }
            else
            {
                _playingVideo = false;
                _isOneShot = false;
                _oneShotFinished = true;
                _isPreparing = false;
                _requestedClip = null;
                if (videoPlayer != null && videoPlayer.isPlaying)
                {
                    videoPlayer.Stop();
                }

                SetScreenTexture(null, screenIdleBackdrop);
                if (fallbackVisualRoot != null)
                {
                    fallbackVisualRoot.gameObject.SetActive(true);
                    fallbackVisualRoot.localPosition = _fallbackOriginPos;
                    fallbackVisualRoot.localRotation = _fallbackOriginRot;
                    fallbackVisualRoot.localScale = _fallbackOriginScale;
                }

                ApplyFallbackSprite(newState);
            }
        }

        public override void SetCostumeLevel(int level)
        {
            // 動画モニター方式では動画・フレーム演出側で表現（必要なら将来オーバーレイ追加可）
        }

        public override void SetMirrorBallActive(bool active)
        {
            if (mirrorBallObject != null) mirrorBallObject.gameObject.SetActive(active);
        }

        public override void SetGoldMode(bool gold)
        {
            _goldMode = gold;
            UpdateFrameGlow();
        }

        private void OnVideoPrepared(VideoPlayer source)
        {
            if (!_playingVideo || source == null) return;
            if (source.clip != _requestedClip) return;

            _isPreparing = false;
            source.time = 0d;
            source.Play();
        }

        private void OnVideoLoopPointReached(VideoPlayer source)
        {
            if (!_playingVideo || source == null) return;
            if (_isOneShot && source.clip == _requestedClip)
            {
                _oneShotFinished = true;
            }
        }

        private VideoClip GetClipForState(HamsterActorState state)
        {
            return state switch
            {
                HamsterActorState.Idle => idleClip,
                HamsterActorState.Dancing => danceClip,
                HamsterActorState.PoseSmallWin => smallWinClip != null ? smallWinClip : danceClip,
                HamsterActorState.PoseMediumWin => mediumWinClip,
                HamsterActorState.PoseBigWin => bigWinClip != null ? bigWinClip : jpcClip,
                HamsterActorState.PoseMiss => missClip,
                HamsterActorState.PoseJpc => jpcClip != null ? jpcClip : bigWinClip,
                _ => idleClip
            };
        }

        private static bool ShouldLoop(HamsterActorState state)
        {
            if (TitleScreenController.IsGalleryOpen) return true;
            return state == HamsterActorState.Idle
                || state == HamsterActorState.Dancing
                || state == HamsterActorState.PoseJpc;
        }

        private void ApplyFallbackSprite(HamsterActorState state)
        {
            if (fallbackRenderer == null) return;
            Sprite sp = state switch
            {
                HamsterActorState.Idle => idleSprite,
                HamsterActorState.Dancing => danceSprite != null ? danceSprite : idleSprite,
                HamsterActorState.PoseMiss => missSprite != null ? missSprite : idleSprite,
                HamsterActorState.PoseSmallWin => smallWinSprite != null ? smallWinSprite : (danceSprite != null ? danceSprite : idleSprite),
                HamsterActorState.PoseMediumWin => mediumWinSprite != null ? mediumWinSprite : (danceSprite != null ? danceSprite : idleSprite),
                HamsterActorState.PoseBigWin => bigWinSprite != null ? bigWinSprite : (jpcSprite != null ? jpcSprite : danceSprite),
                HamsterActorState.PoseJpc => jpcSprite != null ? jpcSprite : (bigWinSprite != null ? bigWinSprite : danceSprite),
                _ => idleSprite
            };
            if (sp != null) fallbackRenderer.sprite = sp;
        }

        private void SetScreenTexture(Texture tex, Color tint)
        {
            if (_runtimeScreenMat == null) return;
            if (_runtimeScreenMat.HasProperty(BaseMapId)) _runtimeScreenMat.SetTexture(BaseMapId, tex);
            if (_runtimeScreenMat.HasProperty(MainTexId)) _runtimeScreenMat.SetTexture(MainTexId, tex);
            if (_runtimeScreenMat.HasProperty(BaseColorId)) _runtimeScreenMat.SetColor(BaseColorId, tint);
            if (_runtimeScreenMat.HasProperty(ColorId)) _runtimeScreenMat.SetColor(ColorId, tint);
        }

        private void UpdateFrameGlow()
        {
            if (frameRenderer == null) return;
            frameRenderer.GetPropertyBlock(_frameMpb);
            if (_goldMode)
            {
                float pulse = 0.7f + 0.3f * Mathf.Sin(Time.time * 12f);
                _frameMpb.SetColor(EmissionColorId, jpcFrameEmission * pulse);
            }
            else
            {
                _frameMpb.SetColor(EmissionColorId, Color.black);
                _frameMpb.SetColor(BaseColorId, normalFrameColor);
            }
            frameRenderer.SetPropertyBlock(_frameMpb);
        }

        private void Update()
        {
            float dt = TitleScreenController.IsGalleryOpen ? Time.unscaledDeltaTime : Time.deltaTime;
            _stateTime += dt;

            if (mirrorBallObject != null && mirrorBallObject.gameObject.activeSelf)
            {
                mirrorBallObject.Rotate(Vector3.up, 180f * dt, Space.Self);
            }

            if (_goldMode)
            {
                UpdateFrameGlow();
            }

            if (!_playingVideo && fallbackVisualRoot != null && fallbackVisualRoot.gameObject.activeSelf)
            {
                AnimateFallbackMochi();
            }
        }

        private void AnimateFallbackMochi()
        {
            if (_state == HamsterActorState.Dancing)
            {
                float beat = _stateTime * 11f;
                float hop = Mathf.Abs(Mathf.Sin(beat)) * 0.14f;
                float sway = Mathf.Sin(beat * 0.5f) * 0.16f;
                fallbackVisualRoot.localPosition = _fallbackOriginPos + new Vector3(sway, hop, 0f);
                fallbackVisualRoot.localRotation = _fallbackOriginRot * Quaternion.Euler(0f, 0f, -Mathf.Sin(beat * 0.5f) * 9f);
                fallbackVisualRoot.localScale = _fallbackOriginScale;
            }
            else if (_state == HamsterActorState.PoseJpc || _state == HamsterActorState.PoseBigWin)
            {
                float beat = _stateTime * 14f;
                float hop = Mathf.Abs(Mathf.Sin(beat)) * 0.20f;
                float pulse = 1.06f + Mathf.Sin(beat * 0.5f) * 0.06f;
                fallbackVisualRoot.localPosition = _fallbackOriginPos + new Vector3(0f, hop, 0f);
                fallbackVisualRoot.localRotation = _fallbackOriginRot * Quaternion.Euler(0f, 0f, Mathf.Sin(beat * 0.5f) * 11f);
                fallbackVisualRoot.localScale = _fallbackOriginScale * pulse;
            }
            else if (_state == HamsterActorState.PoseMediumWin || _state == HamsterActorState.PoseSmallWin)
            {
                float hop = Mathf.Abs(Mathf.Sin(_stateTime * 8f)) * 0.10f;
                fallbackVisualRoot.localPosition = _fallbackOriginPos + new Vector3(0f, hop, 0f);
                fallbackVisualRoot.localRotation = _fallbackOriginRot * Quaternion.Euler(0f, 0f, Mathf.Sin(_stateTime * 6f) * 6f);
                fallbackVisualRoot.localScale = _fallbackOriginScale * 1.04f;
            }
            else if (_state == HamsterActorState.PoseMiss)
            {
                float droop = Mathf.Sin(_stateTime * 2.5f) * 0.02f;
                fallbackVisualRoot.localPosition = _fallbackOriginPos + new Vector3(0f, -0.05f + droop, 0f);
                fallbackVisualRoot.localRotation = _fallbackOriginRot * Quaternion.Euler(0f, 0f, -5f);
                fallbackVisualRoot.localScale = _fallbackOriginScale * 0.94f;
            }
            else
            {
                float breath = Mathf.Sin(_stateTime * 3f) * 0.035f;
                fallbackVisualRoot.localPosition = _fallbackOriginPos;
                fallbackVisualRoot.localRotation = _fallbackOriginRot;
                fallbackVisualRoot.localScale = new Vector3(
                    _fallbackOriginScale.x * (1f - breath * 0.6f),
                    _fallbackOriginScale.y * (1f + breath),
                    _fallbackOriginScale.z);
            }
        }
    }
}
