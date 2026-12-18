using UnityEngine;

namespace HamsterPusher.Lottery
{
    /// <summary>
    /// 透過PNGスプライト（単体／連番フレーム両対応）を Live2D 風の「もちもち伸縮・揺れ・バウンス」で動かす
    /// 2D ハムスター演出アクター（外部SDKゼロ・HamsterActorBase 実装）。
    /// </summary>
    public class SpriteHamsterActor : HamsterActorBase
    {
        [Header("Core Visual")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private SpriteRenderer mainRenderer;
        [SerializeField] private bool faceMainCamera = true;

        [Header("Single Pose Sprites (フォールバック / 単体画像)")]
        [SerializeField] private Sprite idleSprite;       // ① 通常（虚無）
        [SerializeField] private Sprite danceSprite;      // ② ダンス（もちもち揺れ）
        [SerializeField] private Sprite smallWinSprite;   // 小当たり（未設定時は danceSprite を流用）
        [SerializeField] private Sprite mediumWinSprite;  // ③ ほお袋パンパン（もぐもぐ）
        [SerializeField] private Sprite bigWinSprite;     // 大当たり（未設定時は jpcPoseSprite を流用）
        [SerializeField] private Sprite missSprite;       // ④ ズッコケ（ハズレ）
        [SerializeField] private Sprite jpcPoseSprite;    // ⑤ 決めポーズ（JPC）

        [Header("Frame Animation Sprites (連番PNGがあれば自動でコマ送り再生)")]
        [SerializeField] private Sprite[] idleFrames;
        [SerializeField] private Sprite[] danceFrames;
        [SerializeField] private Sprite[] smallWinFrames;
        [SerializeField] private Sprite[] mediumWinFrames;
        [SerializeField] private Sprite[] bigWinFrames;
        [SerializeField] private Sprite[] missFrames;
        [SerializeField] private Sprite[] jpcPoseFrames;

        [Header("Frame Animation Settings")]
        [Tooltip("連番フレームの再生速度 (FPS)")]
        [Range(2f, 30f)]
        [SerializeField] private float animationFps = 10f;

        [Tooltip("連番フレーム再生時にもちもち揺れ（伸縮/傾き）をどの程度重ねるか (0=無効, 1=フル)")]
        [Range(0f, 1f)]
        [SerializeField] private float mochiScaleWhenAnimated = 0.35f;

        [Header("Optional Overlays & Effects")]
        [SerializeField] private GameObject sunglassesOverlay;
        [SerializeField] private GameObject crownOverlay;
        [SerializeField] private Transform mirrorBallObject;

        [Header("Colors")]
        [SerializeField] private Color normalTint = Color.white;
        [SerializeField] private Color goldTintA = new Color(1.0f, 0.96f, 0.72f, 1f);
        [SerializeField] private Color goldTintB = new Color(1.0f, 0.85f, 0.35f, 1f);

        private HamsterActorState _state = HamsterActorState.Idle;
        private float _stateTime;
        private Vector3 _baseLocalPos;
        private Vector3 _baseLocalScale = Vector3.one;
        private Camera _mainCam;
        private bool _goldMode;
        private Sprite[] _activeFrames;

        private void Awake()
        {
            if (visualRoot == null) visualRoot = transform;
            _baseLocalPos = visualRoot.localPosition;
            _baseLocalScale = visualRoot.localScale;
            _mainCam = Camera.main;

            SetCostumeLevel(0);
            SetMirrorBallActive(false);
            SetGoldMode(false);
            ApplyVisualForState(HamsterActorState.Idle);
        }

        public override void SetState(HamsterActorState newState)
        {
            _state = newState;
            _stateTime = 0f;

            visualRoot.localPosition = _baseLocalPos;
            visualRoot.localRotation = Quaternion.identity;
            visualRoot.localScale = _baseLocalScale;

            ApplyVisualForState(newState);

            bool isJpc = newState == HamsterActorState.PoseJpc;
            SetMirrorBallActive(isJpc);
            SetGoldMode(isJpc);
        }

        public override void SetCostumeLevel(int level)
        {
            if (sunglassesOverlay != null) sunglassesOverlay.SetActive(level >= 1);
            if (crownOverlay != null) crownOverlay.SetActive(level >= 2);
        }

        public override void SetMirrorBallActive(bool active)
        {
            if (mirrorBallObject != null) mirrorBallObject.gameObject.SetActive(active);
        }

        public override void SetGoldMode(bool gold)
        {
            _goldMode = gold;
            if (mainRenderer != null && !gold)
            {
                mainRenderer.color = normalTint;
            }
        }

        private void ApplyVisualForState(HamsterActorState state)
        {
            if (mainRenderer == null) return;

            _activeFrames = GetFramesForState(state);
            if (_activeFrames != null && _activeFrames.Length > 0)
            {
                mainRenderer.sprite = _activeFrames[0];
                return;
            }

            Sprite target = state switch
            {
                HamsterActorState.Idle => idleSprite,
                HamsterActorState.Dancing => danceSprite != null ? danceSprite : idleSprite,
                HamsterActorState.PoseMiss => missSprite != null ? missSprite : idleSprite,
                HamsterActorState.PoseSmallWin => smallWinSprite != null ? smallWinSprite : (danceSprite != null ? danceSprite : idleSprite),
                HamsterActorState.PoseMediumWin => mediumWinSprite != null ? mediumWinSprite : (danceSprite != null ? danceSprite : idleSprite),
                HamsterActorState.PoseBigWin => bigWinSprite != null ? bigWinSprite : (jpcPoseSprite != null ? jpcPoseSprite : danceSprite),
                HamsterActorState.PoseJpc => jpcPoseSprite != null ? jpcPoseSprite : (bigWinSprite != null ? bigWinSprite : danceSprite),
                _ => idleSprite
            };

            if (target != null)
            {
                mainRenderer.sprite = target;
            }
        }

        private Sprite[] GetFramesForState(HamsterActorState state)
        {
            return state switch
            {
                HamsterActorState.Idle => HasFrames(idleFrames) ? idleFrames : null,
                HamsterActorState.Dancing => HasFrames(danceFrames) ? danceFrames : null,
                HamsterActorState.PoseMiss => HasFrames(missFrames) ? missFrames : null,
                HamsterActorState.PoseSmallWin => HasFrames(smallWinFrames) ? smallWinFrames : (HasFrames(danceFrames) ? danceFrames : null),
                HamsterActorState.PoseMediumWin => HasFrames(mediumWinFrames) ? mediumWinFrames : null,
                HamsterActorState.PoseBigWin => HasFrames(bigWinFrames) ? bigWinFrames : (HasFrames(jpcPoseFrames) ? jpcPoseFrames : null),
                HamsterActorState.PoseJpc => HasFrames(jpcPoseFrames) ? jpcPoseFrames : null,
                _ => null
            };
        }

        private static bool HasFrames(Sprite[] frames) => frames != null && frames.Length > 0;

        private void Update()
        {
            _stateTime += Time.deltaTime;

            if (mirrorBallObject != null && mirrorBallObject.gameObject.activeSelf)
            {
                mirrorBallObject.Rotate(Vector3.up, 180f * Time.deltaTime, Space.Self);
            }

            if (_goldMode && mainRenderer != null)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(_stateTime * 10f);
                mainRenderer.color = Color.Lerp(goldTintA, goldTintB, pulse);
            }

            bool isPlayingFrames = _activeFrames != null && _activeFrames.Length > 0;
            if (isPlayingFrames && mainRenderer != null)
            {
                int frameIndex = Mathf.FloorToInt(_stateTime * animationFps) % _activeFrames.Length;
                if (_activeFrames[frameIndex] != null)
                {
                    mainRenderer.sprite = _activeFrames[frameIndex];
                }
            }

            float amp = isPlayingFrames ? mochiScaleWhenAnimated : 1f;
            switch (_state)
            {
                case HamsterActorState.Idle:
                    AnimateIdleMochi(amp);
                    break;
                case HamsterActorState.Dancing:
                    AnimateDanceMochi(amp);
                    break;
                case HamsterActorState.PoseMiss:
                    AnimateMissSquash(amp);
                    break;
                case HamsterActorState.PoseSmallWin:
                    AnimateSmallWinBounce(amp);
                    break;
                case HamsterActorState.PoseMediumWin:
                    AnimateCheekMunch(amp);
                    break;
                case HamsterActorState.PoseBigWin:
                    AnimateBigWinSpinJump(amp);
                    break;
                case HamsterActorState.PoseJpc:
                    AnimateJpcVictory(amp);
                    break;
            }
        }

        private void LateUpdate()
        {
            if (!faceMainCamera) return;
            if (_mainCam == null) _mainCam = Camera.main;
            if (_mainCam != null)
            {
                transform.rotation = _mainCam.transform.rotation;
            }
        }

        private void AnimateIdleMochi(float amp)
        {
            float breath = Mathf.Sin(_stateTime * 2.8f) * 0.04f * amp;
            visualRoot.localScale = new Vector3(
                _baseLocalScale.x * (1f - breath * 0.7f),
                _baseLocalScale.y * (1f + breath),
                _baseLocalScale.z);
            visualRoot.localPosition = _baseLocalPos;
            visualRoot.localRotation = Quaternion.identity;
        }

        private void AnimateDanceMochi(float amp)
        {
            float beat = _stateTime * 11f;
            float hop = Mathf.Abs(Mathf.Sin(beat)) * 0.24f * amp;
            float swayX = Mathf.Sin(beat * 0.5f) * 0.28f * amp;
            float tiltZ = -Mathf.Sin(beat * 0.5f) * 11f * amp;
            float stretch = Mathf.Sin(beat * 2f) * 0.08f * amp;

            visualRoot.localPosition = _baseLocalPos + new Vector3(swayX, hop, 0f);
            visualRoot.localRotation = Quaternion.Euler(0f, 0f, tiltZ);
            visualRoot.localScale = new Vector3(
                _baseLocalScale.x * (1f - stretch),
                _baseLocalScale.y * (1f + stretch),
                _baseLocalScale.z);
        }

        private void AnimateMissSquash(float amp)
        {
            float t = Mathf.Clamp01(_stateTime * 6f);
            float squash = Mathf.Lerp(0f, 0.16f * amp, t);
            float wobble = Mathf.Sin(_stateTime * 22f) * 0.02f * amp * (1f - Mathf.Clamp01(_stateTime * 0.8f));

            visualRoot.localPosition = _baseLocalPos + new Vector3(wobble, -0.15f * amp * t, 0f);
            visualRoot.localScale = new Vector3(
                _baseLocalScale.x * (1f + squash),
                _baseLocalScale.y * (1f - squash),
                _baseLocalScale.z);
            visualRoot.localRotation = Quaternion.Euler(0f, 0f, -4f * amp * t);
        }

        private void AnimateSmallWinBounce(float amp)
        {
            float hop = Mathf.Abs(Mathf.Sin(_stateTime * 9.5f)) * 0.26f * amp;
            float stretch = Mathf.Sin(_stateTime * 19f) * 0.09f * amp;

            visualRoot.localPosition = _baseLocalPos + new Vector3(0f, hop, 0f);
            visualRoot.localScale = new Vector3(
                _baseLocalScale.x * (1f - stretch),
                _baseLocalScale.y * (1f + stretch),
                _baseLocalScale.z);
        }

        private void AnimateCheekMunch(float amp)
        {
            float munch = Mathf.Sin(_stateTime * 18f) * 0.07f * amp;
            float hop = Mathf.Abs(Mathf.Sin(_stateTime * 6f)) * 0.08f * amp;

            visualRoot.localPosition = _baseLocalPos + new Vector3(0f, hop, 0f);
            visualRoot.localScale = new Vector3(
                _baseLocalScale.x * (1.0f + 0.06f * amp + munch),
                _baseLocalScale.y * (1.0f - 0.02f * amp - munch * 0.5f),
                _baseLocalScale.z);
        }

        private void AnimateBigWinSpinJump(float amp)
        {
            float hop = Mathf.Abs(Mathf.Sin(_stateTime * 8f)) * 0.45f * amp;
            float pulse = 1.0f + (0.10f + Mathf.Sin(_stateTime * 14f) * 0.08f) * amp;
            float tiltZ = Mathf.Sin(_stateTime * 12f) * 14f * amp;

            visualRoot.localPosition = _baseLocalPos + new Vector3(0f, hop, 0f);
            visualRoot.localRotation = Quaternion.Euler(0f, 0f, tiltZ);
            visualRoot.localScale = _baseLocalScale * pulse;
        }

        private void AnimateJpcVictory(float amp)
        {
            float hop = Mathf.Abs(Mathf.Sin(_stateTime * 7.5f)) * 0.35f * amp;
            float pulse = 1.0f + (0.12f + Mathf.Sin(_stateTime * 12f) * 0.07f) * amp;
            float tiltZ = Mathf.Sin(_stateTime * 7.5f) * 8f * amp;

            visualRoot.localPosition = _baseLocalPos + new Vector3(0f, hop, 0f);
            visualRoot.localRotation = Quaternion.Euler(0f, 0f, tiltZ);
            visualRoot.localScale = _baseLocalScale * pulse;
        }
    }
}
