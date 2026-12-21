using UnityEngine;

namespace HamsterPusher.Lottery
{
    public enum HamsterActorState
    {
        Idle,
        Dancing,
        PoseMiss,
        PoseSmallWin,
        PoseMediumWin,
        PoseBigWin,
        PoseJpc
    }

    /// <summary>
    /// 3Dモデル / 2D Sprite（パーツ分割・Live2D風・Animator等）のいずれにも依存しない
    /// ハムスター演出アクターの共通抽象基底クラス。
    /// 本番モデルへ差し替える際は本クラスを継承し、Assets/_Project/Prefabs/Hamster_Custom.prefab として保存する。
    /// </summary>
    public abstract class HamsterActorBase : MonoBehaviour
    {
        public abstract void SetState(HamsterActorState newState);
        public abstract void SetCostumeLevel(int level);
        public abstract void SetMirrorBallActive(bool active);
        public abstract void SetGoldMode(bool gold);

        /// <summary>
        /// 動画アクター等で、現在の非ループ演出クリップが再生中かどうか（未実装アクターは false）。
        /// </summary>
        public virtual bool IsPlayingOneShotClip => false;

        /// <summary>
        /// 現在の非ループ演出クリップが最後まで再生完了したかどうか。
        /// </summary>
        public virtual bool HasOneShotClipFinished => true;

        /// <summary>
        /// 動画の Prepare 待ち中かどうか（待機時間から準備ラグを除外するため）。
        /// </summary>
        public virtual bool IsPreparingClip => false;
    }
}
