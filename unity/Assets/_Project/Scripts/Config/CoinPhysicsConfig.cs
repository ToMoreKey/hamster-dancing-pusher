using UnityEngine;

namespace HamsterPusher.Config
{
    [CreateAssetMenu(fileName = "CoinPhysicsConfig", menuName = "HamsterPusher/Config/Coin Physics Config")]
    public class CoinPhysicsConfig : ScriptableObject
    {
        [Header("Pool & Value")]
        [Min(50)]
        public int initialNormalPoolSize = 420;

        [Min(10)]
        public int initialHighValuePoolSize = 60;

        [Min(1)]
        public int normalCoinValue = 1;

        [Min(2)]
        public int highValueCoinValue = 10;

        [Header("Coin Launch (Player Input)")]
        [Tooltip("長押し連射の間隔 (秒)")]
        [Min(0.05f)]
        public float launchInterval = 0.14f;

        [Tooltip("投入時の初速")]
        public Vector3 launchVelocity = new Vector3(0f, -2.0f, -0.35f);

        [Tooltip("投入時のランダムな横ブレ・速度ゆらぎ")]
        public float launchVelocityJitter = 0.25f;

        [Tooltip("投入時のランダム角速度")]
        public float launchAngularJitter = 2.5f;

        [Header("Payout Shooter")]
        [Tooltip("1秒あたりの最大払い出し枚数（フレーム分散による爆発防止）")]
        [Range(5f, 40f)]
        public float payoutCoinsPerSecond = 20f;

        [Tooltip("払い出し時の初速")]
        public Vector3 payoutBaseVelocity = new Vector3(0f, -2.5f, -2.2f);

        [Tooltip("払い出し時の左右ばらつき")]
        public float payoutSpreadX = 1.6f;

        [Header("PhysX Optimization")]
        [Tooltip("この速度未満になったら ContinuousDynamic から Discrete へ戻す")]
        [Min(0.1f)]
        public float fastSpeedThreshold = 2.2f;

        [Tooltip("連続衝突判定を解除するまでの最短猶予時間 (秒)")]
        [Min(0.05f)]
        public float continuousGraceDuration = 0.35f;

        [Header("Density Optimizer (High-Value Merge)")]
        [Tooltip("自動高額メダル変換を有効にするか")]
        public bool enableHighValueConversion = true;

        [Tooltip("変換チェック間隔 (秒)")]
        [Min(0.2f)]
        public float optimizationCheckInterval = 0.5f;

        [Tooltip("通常コインがこの枚数を超えたら高額メダルへ統合開始")]
        [Min(50)]
        public int normalCoinThreshold = 320;

        [Tooltip("統合対象とする静止・低速コインの速度上限")]
        [Min(0.01f)]
        public float mergeMaxSpeed = 0.35f;
    }
}
