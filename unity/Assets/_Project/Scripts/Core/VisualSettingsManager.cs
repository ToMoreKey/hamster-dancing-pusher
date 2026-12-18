using UnityEngine;

namespace HamsterPusher.Core
{
    /// <summary>
    /// メダルの金属反射（Metallic / Smoothness / ReflectionProbe）をリアルタイムに ON/OFF 切替する設定マネージャー。
    /// </summary>
    public class VisualSettingsManager : MonoBehaviour
    {
        [Header("Target Materials & Probe")]
        [SerializeField] private Material normalCoinMaterial;
        [SerializeField] private Material highValueCoinMaterial;
        [SerializeField] private ReflectionProbe cabinetReflectionProbe;

        [Header("Reflection ON Preset (Balanced Gloss)")]
        [SerializeField, Range(0f, 1f)] private float onMetallic = 0.72f;
        [SerializeField, Range(0f, 1f)] private float onSmoothness = 0.56f;

        [Header("Reflection OFF Preset (Soft Matte)")]
        [SerializeField, Range(0f, 1f)] private float offMetallic = 0.05f;
        [SerializeField, Range(0f, 1f)] private float offSmoothness = 0.14f;

        private static readonly int MetallicId = Shader.PropertyToID("_Metallic");
        private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");

        public bool CoinReflectionEnabled { get; private set; } = true;

        private void Awake()
        {
            ApplyCurrentSetting();
        }

        public void SetCoinReflectionEnabled(bool enabled)
        {
            CoinReflectionEnabled = enabled;
            ApplyCurrentSetting();
        }

        public void ToggleCoinReflection()
        {
            SetCoinReflectionEnabled(!CoinReflectionEnabled);
        }

        private void ApplyCurrentSetting()
        {
            float metallic = CoinReflectionEnabled ? onMetallic : offMetallic;
            float smoothness = CoinReflectionEnabled ? onSmoothness : offSmoothness;

            ApplyToMaterial(normalCoinMaterial, metallic, smoothness);
            ApplyToMaterial(highValueCoinMaterial, metallic, smoothness);

            if (cabinetReflectionProbe != null)
            {
                cabinetReflectionProbe.enabled = CoinReflectionEnabled;
            }
        }

        private static void ApplyToMaterial(Material mat, float metallic, float smoothness)
        {
            if (mat == null) return;
            if (mat.HasProperty(MetallicId)) mat.SetFloat(MetallicId, metallic);
            if (mat.HasProperty(SmoothnessId)) mat.SetFloat(SmoothnessId, smoothness);
        }
    }
}
