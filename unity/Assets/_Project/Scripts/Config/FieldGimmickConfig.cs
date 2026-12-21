using UnityEngine;

namespace HamsterPusher.Config
{
    [CreateAssetMenu(fileName = "FieldGimmickConfig", menuName = "HamsterPusher/Config/Field Gimmick Config")]
    public class FieldGimmickConfig : ScriptableObject
    {
        [Header("Field Ball (Golden Orb)")]
        [Tooltip("JPC「ひまわりの種・収穫ラッシュ」確定突入に必要なボール数")]
        [Min(1)] public int ballsRequiredForJpc = 7;

        [Tooltip("フィールド上に同時に存在できる最大ボール数")]
        [Range(1, 5)] public int maxActiveBalls = 3;

        [Tooltip("起動時にフィールドへ初期配置するボール数")]
        [Range(0, 3)] public int initialFieldBalls = 1;

        [Tooltip("コインを何枚投入するごとに新しいボールを1個ドロップするか")]
        [Min(10)] public int insertsPerBallDrop = 40;

        [Tooltip("ボール1個を手前獲得口へ落としたときのボーナス枚数")]
        [Min(0)] public int ballDropBonusCoins = 30;

        [Tooltip("サイド落ちしたボールをロストさせずフィールド奥へ再投入する")]
        public bool respawnSideOutBall = true;

        [Header("Coin Tower")]
        [Tooltip("コインタワーの通常コイン段数")]
        [Range(4, 16)] public int towerNormalLayers = 10;

        [Tooltip("タワー頂上に高額メダル(10枚コイン)を載せるか")]
        public bool placeHighValueCoinOnTop = true;

        [Tooltip("1段あたりのコイン厚み間隔 (CoinMesh高さ 0.060 + 微小クリアランス)")]
        [Min(0.04f)] public float towerLayerHeight = 0.063f;

        [Tooltip("中当たり時にタワーが出現する確率")]
        [Range(0f, 1f)] public float mediumWinTowerChance = 0.35f;
    }
}
