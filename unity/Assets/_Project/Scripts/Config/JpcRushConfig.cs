using UnityEngine;

namespace HamsterPusher.Config
{
    [CreateAssetMenu(fileName = "JpcRushConfig", menuName = "HamsterPusher/Config/JPC Rush Config")]
    public class JpcRushConfig : ScriptableObject
    {
        [Header("Core Rush Rules")]
        [Tooltip("継続抽選の当選確率 (基準: 0.80 = 80%)")]
        [Range(0.1f, 0.99f)]
        public float continuationRate = 0.80f;

        [Tooltip("1継続ごとの基本配当枚数")]
        [Min(10)]
        public int payoutPerRound = 50;

        [Tooltip("プログレッシブJPを獲得する規定継続数 (例: 5連 または 10連)")]
        [Min(2)]
        public int progressiveJpTargetStreak = 5;

        [Tooltip("終了演出を引いた際の「おかわり！」復活確率")]
        [Range(0f, 0.95f)]
        public float revivalRate = 0.22f;

        [Header("Payout Optimization")]
        [Tooltip("JP獲得時の大量払い出しで高額メダル(10枚コイン)を併用するか")]
        public bool useHighValueCoinsForJpPayout = true;

        [Tooltip("高額メダル1枚あたりの価値 (CoinPhysicsConfig と合わせる)")]
        [Min(2)]
        public int highValueCoinUnit = 10;

        [Header("Staging & Timing (Seconds)")]
        [Min(0.3f)] public float introDuration = 2.6f;
        [Min(0.4f)] public float roundDanceDuration = 4.2f;
        [Min(0.4f)] public float continueRevealDuration = 5.2f;
        [Min(0.5f)] public float jpCelebrationDuration = 5.0f;
        [Min(0.5f)] public float failSuspenseDuration = 2.8f;
        [Min(0.5f)] public float revivalDuration = 3.2f;
        [Min(0.5f)] public float outroDuration = 2.8f;

        [Header("Lighting & Camera")]
        [Range(0.05f, 1.0f)] public float darkenedLightIntensity = 0.22f;
        public Vector3 jpcCameraOffset = new Vector3(0f, -1.35f, 6.8f);
        public float jpcCameraPitchOffset = -16f;
    }
}
