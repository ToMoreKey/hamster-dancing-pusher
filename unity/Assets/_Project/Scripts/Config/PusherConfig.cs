using UnityEngine;

namespace HamsterPusher.Config
{
    [CreateAssetMenu(fileName = "PusherConfig", menuName = "HamsterPusher/Config/Pusher Config")]
    public class PusherConfig : ScriptableObject
    {
        [Header("Upper Pusher (Main Moving Table)")]
        [Tooltip("上段プッシャーの前後ストローク距離 (Unity units)")]
        [Min(0.1f)]
        public float upperStrokeLength = 2.4f;

        [Tooltip("上段プッシャーの1往復にかかる秒数")]
        [Min(0.5f)]
        public float upperCycleDuration = 3.2f;

        [Tooltip("0〜1の周期に対する前後位置カーブ (0=最奥, 1=最手前)")]
        public AnimationCurve upperMotionCurve = new AnimationCurve(
            new Keyframe(0f, 0f, 0f, 0f),
            new Keyframe(0.5f, 1f, 0f, 0f),
            new Keyframe(1f, 0f, 0f, 0f)
        );

        [Header("Lower Table (Optional Sub-Pusher)")]
        [Tooltip("下段テーブルも微小に前後稼働させるか（false=実機標準の固定下段ベース）")]
        public bool enableLowerPusherMotion = false;

        [Tooltip("下段可動時のストローク距離")]
        [Min(0f)]
        public float lowerStrokeLength = 0.6f;

        [Tooltip("上段に対する位相差 (0〜1)")]
        [Range(0f, 1f)]
        public float lowerPhaseOffset = 0.5f;
    }
}
