using HamsterPusher.Lottery;
using UnityEngine;

namespace HamsterPusher.UI
{
    /// <summary>
    /// 筐体のマーキーLED電球群・サイドカバーLEDを、通常／ダンス／JPC収穫ラッシュに連動して
    /// MaterialPropertyBlock（GCゼロ）でチェイス発光させるコントローラー。
    /// </summary>
    public class CabinetLightController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private DanceLotteryController lotteryController;
        [SerializeField] private JpcRushController jpcRushController;
        [SerializeField] private MeshRenderer[] marqueeLedRenderers;
        [SerializeField] private MeshRenderer[] sideLedRenderers;

        [Header("Colors (HDR Emission)")]
        [SerializeField] private Color warmIdleColor = new Color(1.0f, 0.80f, 0.28f);
        [SerializeField] private Color danceAccentColor = new Color(0.25f, 0.92f, 1.0f);
        [SerializeField] private Color winFlashColor = new Color(1.0f, 0.95f, 0.55f);

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private MaterialPropertyBlock _mpb;

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
        }

        private void Update()
        {
            bool isJpc = jpcRushController != null && jpcRushController.IsRushActive;
            bool isDancing = lotteryController != null && lotteryController.CurrentPhase == DanceLotteryController.LotteryPhase.Dancing;
            bool isPoseReveal = lotteryController != null && lotteryController.CurrentPhase == DanceLotteryController.LotteryPhase.PoseReveal;

            float t = Time.time;

            if (isJpc)
            {
                UpdateRainbowChase(marqueeLedRenderers, t, speed: 2.2f, intensity: 3.4f);
                UpdateRainbowChase(sideLedRenderers, t, speed: 2.6f, intensity: 3.0f);
            }
            else if (isPoseReveal)
            {
                float flash = 0.5f + 0.5f * Mathf.Sin(t * 20f);
                Color c = Color.Lerp(warmIdleColor * 1.4f, winFlashColor * 3.6f, flash);
                ApplyUniform(marqueeLedRenderers, c, winFlashColor);
                ApplyUniform(sideLedRenderers, c * 0.9f, winFlashColor);
            }
            else if (isDancing)
            {
                UpdateWaveChase(marqueeLedRenderers, t, speed: 7.5f, warmIdleColor, danceAccentColor, 1.2f, 2.8f);
                UpdateWaveChase(sideLedRenderers, t, speed: 6.0f, warmIdleColor, danceAccentColor, 1.1f, 2.5f);
            }
            else
            {
                // 通常時：温かいマーキー電球がゆったりチェイス点灯
                UpdateWaveChase(marqueeLedRenderers, t, speed: 2.8f, warmIdleColor, winFlashColor, 0.9f, 2.3f);
                UpdateWaveChase(sideLedRenderers, t, speed: 2.2f, warmIdleColor, winFlashColor, 0.8f, 2.1f);
            }
        }

        private void UpdateWaveChase(
            MeshRenderer[] renderers, float time, float speed,
            Color baseCol, Color peakCol, float minIntensity, float maxIntensity)
        {
            if (renderers == null || renderers.Length == 0) return;

            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null) continue;

                float wave = 0.5f + 0.5f * Mathf.Sin(time * speed - i * 0.75f);
                Color col = Color.Lerp(baseCol, peakCol, wave);
                float intensity = Mathf.Lerp(minIntensity, maxIntensity, wave);
                SetLedColor(r, col * intensity, col);
            }
        }

        private void UpdateRainbowChase(MeshRenderer[] renderers, float time, float speed, float intensity)
        {
            if (renderers == null || renderers.Length == 0) return;

            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null) continue;

                float hue = Mathf.Repeat(time * speed + i / (float)Mathf.Max(1, renderers.Length), 1f);
                Color rgb = Color.HSVToRGB(hue, 0.90f, 1f);
                SetLedColor(r, rgb * intensity, rgb);
            }
        }

        private void ApplyUniform(MeshRenderer[] renderers, Color emissionColor, Color baseColor)
        {
            if (renderers == null) return;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                {
                    SetLedColor(renderers[i], emissionColor, baseColor);
                }
            }
        }

        private void SetLedColor(MeshRenderer renderer, Color emission, Color baseColor)
        {
            renderer.GetPropertyBlock(_mpb);
            _mpb.SetColor(EmissionColorId, emission);
            _mpb.SetColor(BaseColorId, baseColor);
            renderer.SetPropertyBlock(_mpb);
        }
    }
}
