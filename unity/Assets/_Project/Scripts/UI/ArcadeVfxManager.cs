using UnityEngine;

namespace HamsterPusher.UI
{
    /// <summary>
    /// 外部アセットゼロでチャッカー通過スパーク・獲得キラキラ・JPC紙吹雪＆祝砲バーストを再生する軽量VFXマネージャー。
    /// </summary>
    public class ArcadeVfxManager : MonoBehaviour
    {
        [SerializeField] private ParticleSystem chuckerSparkPs;
        [SerializeField] private ParticleSystem winSparklePs;
        [SerializeField] private ParticleSystem jpcConfettiPs;
        [SerializeField] private ParticleSystem stageBurstPs;

        private float _lastWinSparkleTime;

        public void PlayChuckerSpark(Vector3 worldPos)
        {
            if (chuckerSparkPs == null) return;
            chuckerSparkPs.transform.position = worldPos + new Vector3(0f, 0.25f, 0f);
            chuckerSparkPs.Emit(14);
        }

        public void PlayWinCoinSparkle(Vector3 worldPos)
        {
            if (winSparklePs == null) return;
            if (Time.unscaledTime - _lastWinSparkleTime < 0.07f) return;
            _lastWinSparkleTime = Time.unscaledTime;

            winSparklePs.transform.position = new Vector3(
                Mathf.Clamp(worldPos.x, -1.9f, 1.9f),
                -0.35f,
                -2.65f);
            winSparklePs.Emit(6);
        }

        public void PlayStageBurst(int count = 36)
        {
            if (stageBurstPs == null) return;
            stageBurstPs.Emit(count);
        }

        public void SetJpcConfettiActive(bool active)
        {
            if (jpcConfettiPs == null) return;
            var emission = jpcConfettiPs.emission;
            emission.enabled = active;
            if (active && !jpcConfettiPs.isPlaying)
            {
                jpcConfettiPs.Play();
            }
        }
    }
}
