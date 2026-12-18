using UnityEngine;

namespace HamsterPusher.Config
{
    [CreateAssetMenu(fileName = "PusherConfig", menuName = "HamsterPusher/Config/Pusher Config")]
    public class PusherConfig : ScriptableObject
    {
        [Header("Upper Pusher (1st Tier Moving Table)")]
        [Tooltip("1段目プッシャーの前後ストローク距離 (Unity units)")]
        [Min(0.1f)]
        public float upperStrokeLength = 1.0f;

        [Tooltip("プッシャーの1往復にかかる秒数")]
        [Min(0.5f)]
        public float upperCycleDuration = 2.6f;

        [Tooltip("0〜1の周期に対する前後位置カーブ (0=最奥, 1=最手前)")]
        public AnimationCurve upperMotionCurve = new AnimationCurve(
            new Keyframe(0f, 0f, 0f, 0f),
            new Keyframe(0.5f, 1f, 0f, 0f),
            new Keyframe(1f, 0f, 0f, 0f)
        );

        [Header("Lower Pusher (2nd Tier Moving Table)")]
        [Tooltip("2段目プッシャーを前後稼働させる（2段プッシャー標準）")]
        public bool enableLowerPusherMotion = true;

        [Tooltip("2段目プッシャーの前後ストローク距離")]
        [Min(0f)]
        public float lowerStrokeLength = 1.1f;

        [Tooltip("1段目に対する位相差 (0.5=交互動作, 0=同期動作)")]
        [Range(0f, 1f)]
        public float lowerPhaseOffset = 0.5f;
    }
}
