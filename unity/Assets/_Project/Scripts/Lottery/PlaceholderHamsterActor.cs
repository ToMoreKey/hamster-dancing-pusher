using UnityEngine;

namespace HamsterPusher.Lottery
{
    public class PlaceholderHamsterActor : MonoBehaviour
    {
        public enum ActorState
        {
            Idle,
            Dancing,
            PoseMiss,
            PoseSmallWin,
            PoseMediumWin,
            PoseBigWin,
            PoseJpc
        }

        [Header("Body Parts")]
        [SerializeField] private Transform bodyRoot;
        [SerializeField] private Transform leftArm;
        [SerializeField] private Transform rightArm;
        [SerializeField] private Transform leftCheek;
        [SerializeField] private Transform rightCheek;

        [Header("Costume & Effects")]
        [SerializeField] private GameObject sunglassesObject;
        [SerializeField] private GameObject crownObject;
        [SerializeField] private Transform mirrorBallObject;
        [SerializeField] private MeshRenderer[] bodyRenderers;
        [SerializeField] private Material normalBodyMaterial;
        [SerializeField] private Material goldBodyMaterial;

        private ActorState _state = ActorState.Idle;
        private float _stateTime;
        private Vector3 _bodyOriginLocalPos;
        private Vector3 _cheekOriginScale = Vector3.one;

        private void Awake()
        {
            if (bodyRoot == null) bodyRoot = transform;
            _bodyOriginLocalPos = bodyRoot.localPosition;
            if (leftCheek != null) _cheekOriginScale = leftCheek.localScale;
            SetCostumeLevel(0);
            SetMirrorBallActive(false);
            SetGoldMode(false);
        }

        public void SetState(ActorState newState)
        {
            _state = newState;
            _stateTime = 0f;

            // Reset transforms cleanly
            bodyRoot.localPosition = _bodyOriginLocalPos;
            bodyRoot.localRotation = Quaternion.identity;
            bodyRoot.localScale = Vector3.one;

            if (leftCheek != null) leftCheek.localScale = _cheekOriginScale;
            if (rightCheek != null) rightCheek.localScale = _cheekOriginScale;
            if (leftArm != null) leftArm.localRotation = Quaternion.identity;
            if (rightArm != null) rightArm.localRotation = Quaternion.identity;

            bool isJpc = newState == ActorState.PoseJpc;
            SetMirrorBallActive(isJpc);
            SetGoldMode(isJpc);
        }

        public void SetCostumeLevel(int level)
        {
            if (sunglassesObject != null) sunglassesObject.SetActive(level >= 1);
            if (crownObject != null) crownObject.SetActive(level >= 2);
        }

        public void SetMirrorBallActive(bool active)
        {
            if (mirrorBallObject != null) mirrorBallObject.gameObject.SetActive(active);
        }

        public void SetGoldMode(bool gold)
        {
            if (bodyRenderers == null || bodyRenderers.Length == 0) return;
            Material targetMat = gold ? goldBodyMaterial : normalBodyMaterial;
            if (targetMat == null) return;

            for (int i = 0; i < bodyRenderers.Length; i++)
            {
                if (bodyRenderers[i] != null)
                {
                    bodyRenderers[i].sharedMaterial = targetMat;
                }
            }
        }

        private void Update()
        {
            _stateTime += Time.deltaTime;

            if (mirrorBallObject != null && mirrorBallObject.gameObject.activeSelf)
            {
                mirrorBallObject.Rotate(Vector3.up, 180f * Time.deltaTime, Space.Self);
            }

            switch (_state)
            {
                case ActorState.Idle:
                    AnimateIdle();
                    break;
                case ActorState.Dancing:
                    AnimateDancing();
                    break;
                case ActorState.PoseMiss:
                    AnimateMiss();
                    break;
                case ActorState.PoseSmallWin:
                    AnimateSmallWin();
                    break;
                case ActorState.PoseMediumWin:
                    AnimateMediumWin();
                    break;
                case ActorState.PoseBigWin:
                    AnimateBigWin();
                    break;
                case ActorState.PoseJpc:
                    AnimateJpc();
                    break;
            }
        }

        private void AnimateIdle()
        {
            float breath = 1f + Mathf.Sin(_stateTime * 3.0f) * 0.03f;
            bodyRoot.localScale = new Vector3(1f / Mathf.Sqrt(breath), breath, 1f / Mathf.Sqrt(breath));
            bodyRoot.localPosition = _bodyOriginLocalPos;
            bodyRoot.localRotation = Quaternion.Euler(0f, Mathf.Sin(_stateTime * 1.2f) * 6f, 0f);
        }

        private void AnimateDancing()
        {
            float beat = _stateTime * 11f;
            float hop = Mathf.Abs(Mathf.Sin(beat)) * 0.28f;
            float swayX = Mathf.Sin(beat * 0.5f) * 0.35f;
            float tiltZ = -Mathf.Sin(beat * 0.5f) * 14f;

            bodyRoot.localPosition = _bodyOriginLocalPos + new Vector3(swayX, hop, 0f);
            bodyRoot.localRotation = Quaternion.Euler(0f, Mathf.Sin(beat * 0.5f) * 18f, tiltZ);

            float armWave = Mathf.Sin(beat) * 45f;
            if (leftArm != null) leftArm.localRotation = Quaternion.Euler(0f, 0f, 35f + armWave);
            if (rightArm != null) rightArm.localRotation = Quaternion.Euler(0f, 0f, -35f + armWave);
        }

        private void AnimateMiss()
        {
            // コテンと横へ転ぶ
            float t = Mathf.Clamp01(_stateTime * 5f);
            float roll = Mathf.Lerp(0f, 85f, t);
            bodyRoot.localPosition = _bodyOriginLocalPos + new Vector3(0.25f * t, -0.18f * t, 0f);
            bodyRoot.localRotation = Quaternion.Euler(0f, 0f, -roll);
        }

        private void AnimateSmallWin()
        {
            // ピョンと背伸びして立ち上がり＋手振り
            float hop = Mathf.Abs(Mathf.Sin(_stateTime * 9f)) * 0.22f;
            bodyRoot.localPosition = _bodyOriginLocalPos + new Vector3(0f, hop, 0f);
            bodyRoot.localScale = new Vector3(0.92f, 1.15f, 0.92f);

            float wave = Mathf.Sin(_stateTime * 16f) * 35f;
            if (leftArm != null) leftArm.localRotation = Quaternion.Euler(0f, 0f, 110f + wave);
            if (rightArm != null) rightArm.localRotation = Quaternion.Euler(0f, 0f, -110f - wave);
        }

        private void AnimateMediumWin()
        {
            // 頬袋パンパン＆もぐもぐ振動
            float puff = 1.45f + Mathf.Sin(_stateTime * 18f) * 0.2f;
            if (leftCheek != null) leftCheek.localScale = _cheekOriginScale * puff;
            if (rightCheek != null) rightCheek.localScale = _cheekOriginScale * puff;

            float bounce = Mathf.Abs(Mathf.Sin(_stateTime * 10f)) * 0.16f;
            bodyRoot.localPosition = _bodyOriginLocalPos + new Vector3(0f, bounce, 0f);
            bodyRoot.localRotation = Quaternion.Euler(0f, Mathf.Sin(_stateTime * 8f) * 14f, 0f);
        }

        private void AnimateBigWin()
        {
            // 高速バック転 (720度回転＋ハイジャンプ)
            float duration = 1.2f;
            float t = Mathf.Clamp01(_stateTime / duration);
            float jump = Mathf.Sin(t * Mathf.PI) * 1.1f;
            float spinX = -t * 720f;

            bodyRoot.localPosition = _bodyOriginLocalPos + new Vector3(0f, jump, 0f);
            bodyRoot.localRotation = Quaternion.Euler(spinX, 0f, 0f);
            bodyRoot.localScale = Vector3.one * (1f + Mathf.Sin(t * Mathf.PI) * 0.15f);
        }

        private void AnimateJpc()
        {
            // 黄金の決めポーズ＋ミラーボール回転＋連続ジャンプ
            float jump = Mathf.Abs(Mathf.Sin(_stateTime * 8f)) * 0.55f;
            float spinY = _stateTime * 240f;
            bodyRoot.localPosition = _bodyOriginLocalPos + new Vector3(0f, jump, 0f);
            bodyRoot.localRotation = Quaternion.Euler(0f, spinY, 0f);
            bodyRoot.localScale = Vector3.one * (1.15f + Mathf.Sin(_stateTime * 14f) * 0.08f);

            if (leftArm != null) leftArm.localRotation = Quaternion.Euler(0f, 0f, 135f);
            if (rightArm != null) rightArm.localRotation = Quaternion.Euler(0f, 0f, -135f);
        }
    }
}
