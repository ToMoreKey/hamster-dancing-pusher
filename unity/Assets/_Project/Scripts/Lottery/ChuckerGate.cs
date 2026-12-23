using HamsterPusher.Audio;
using HamsterPusher.Config;
using HamsterPusher.Core;
using HamsterPusher.Mechanics;
using HamsterPusher.UI;
using UnityEngine;

namespace HamsterPusher.Lottery
{
    public class ChuckerGate : MonoBehaviour
    {
        [SerializeField] private int gateId = 1;
        [SerializeField] private float retriggerCooldown = 1.5f;
        [SerializeField] private GameSessionState sessionState;
        [SerializeField] private DanceLotteryConfig lotteryConfig;
        [SerializeField] private ProceduralAudioManager audioManager;
        [SerializeField] private ChuckerVisualFeedback visualFeedback;
        [SerializeField] private ArcadeVfxManager vfxManager;

        private void OnTriggerEnter(Collider other)
        {
            if (!other.TryGetComponent<CoinEntity>(out var coin))
            {
                coin = other.GetComponentInParent<CoinEntity>();
            }

            if (coin == null || !coin.IsActiveInField) return;
            if (!coin.TryMarkChuckerPassed(gateId, retriggerCooldown)) return;
            if (sessionState == null) return;

            LotteryTicket ticket = lotteryConfig != null
                ? lotteryConfig.RollTicket(sessionState.IsFeverActive)
                : new LotteryTicket
                {
                    Outcome = DanceOutcomeType.SmallWin,
                    SeedColor = ReserveSeedColor.Normal,
                    PayoutCoins = 15,
                    CostumeLevel = 0,
                    PoseLabel = "立ち上がり (+15枚)"
                };

            sessionState.TryEnqueueLotteryTicket(ticket, countAsChuckerHit: true);
            audioManager?.PlayChuckerHit();
            visualFeedback?.TriggerHitFlash();
            vfxManager?.PlayChuckerSpark(transform.position);
        }
    }
}
