using UnityEngine;

namespace HamsterPusher.Lottery
{
    /// <summary>
    /// チャッカー通過時に LED フレームを瞬間発光＆軽くバウンスさせる実機風リアクション。
    /// </summary>
    public class ChuckerVisualFeedback : MonoBehaviour
    {
        [SerializeField] private Transform animatedRoot;
        [SerializeField] private MeshRenderer[] emissiveRenderers;
        [SerializeField] private Color idleEmissionColor = new Color(0.10f, 0.75f, 0.90f) * 1.4f;
        [SerializeField] private Color hitEmissionColor = new Color(1.0f, 0.92f, 0.35f) * 3.8f;
        [SerializeField] private float flashDuration = 0.28f;

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private MaterialPropertyBlock _mpb;
        private Vector3 _originScale = Vector3.one;
        private float _flashTimer;

        private void Awake()
        {
            if (animatedRoot == null) animatedRoot = transform;
            _originScale = animatedRoot.localScale;
            _mpb = new MaterialPropertyBlock();
            ApplyEmission(idleEmissionColor);
        }

        public void TriggerHitFlash()
        {
            _flashTimer = flashDuration;
        }

        private void Update()
        {
            if (_flashTimer > 0f)
            {
                _flashTimer = Mathf.Max(0f, _flashTimer - Time.deltaTime);
                float t = _flashTimer / Mathf.Max(0.01f, flashDuration);
                ApplyEmission(Color.Lerp(idleEmissionColor, hitEmissionColor, t));

                float bounce = 1f + Mathf.Sin(t * Mathf.PI) * 0.14f;
                animatedRoot.localScale = _originScale * bounce;
            }
            else
            {
                float idlePulse = 0.85f + 0.15f * Mathf.Sin(Time.time * 3.5f);
                ApplyEmission(idleEmissionColor * idlePulse);
                animatedRoot.localScale = _originScale;
            }
        }

        private void ApplyEmission(Color color)
        {
            if (emissiveRenderers == null) return;
            for (int i = 0; i < emissiveRenderers.Length; i++)
            {
                if (emissiveRenderers[i] == null) continue;
                emissiveRenderers[i].GetPropertyBlock(_mpb);
                _mpb.SetColor(EmissionColorId, color);
                emissiveRenderers[i].SetPropertyBlock(_mpb);
            }
        }
    }
}
