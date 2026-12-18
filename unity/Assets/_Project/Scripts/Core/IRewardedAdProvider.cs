using System;

namespace HamsterPusher.Core
{
    /// <summary>
    /// 将来 AdMob 等のリワード広告 SDK へ差し替えるための抽象インターフェース。
    /// </summary>
    public interface IRewardedAdProvider
    {
        bool IsReady { get; }
        void ShowRewardedAd(Action<bool> onCompleted);
    }

    /// <summary>
    /// 開発・プロトタイプ用のモック実装（即座に視聴完了として報酬付与）。
    /// </summary>
    public sealed class MockRewardedAdProvider : IRewardedAdProvider
    {
        public bool IsReady => true;

        public void ShowRewardedAd(Action<bool> onCompleted)
        {
            onCompleted?.Invoke(true);
        }
    }
}
