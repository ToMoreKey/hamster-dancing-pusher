using HamsterPusher.Lottery;
using UnityEngine;

namespace HamsterPusher.Config
{
    [CreateAssetMenu(fileName = "DanceLotteryConfig", menuName = "HamsterPusher/Config/Dance Lottery Config")]
    public class DanceLotteryConfig : ScriptableObject
    {
        [Header("Outcome Weights (Relative Probability)")]
        [Min(0)] public int missWeight = 42;
        [Min(0)] public int smallWinWeight = 35;
        [Min(0)] public int mediumWinWeight = 15;
        [Min(0)] public int bigWinWeight = 6;
        [Min(0)] public int jpcTriggerWeight = 2;

        [Header("Payout Coins")]
        [Min(0)] public int smallWinCoins = 15;
        [Min(0)] public int mediumWinCoins = 40;
        [Min(0)] public int bigWinCoins = 100;
        [Tooltip("M2での仮JPC突入ボーナス枚数（M3で収穫ラッシュ本編へ接続）")]
        [Min(0)] public int jpcPlaceholderCoins = 50;

        [Header("Timing (Seconds)")]
        [Min(0.3f)] public float missDanceDuration = 1.8f;
        [Min(0.3f)] public float winDanceDuration = 2.6f;
        [Min(0.3f)] public float bigDanceDuration = 3.2f;
        [Min(0.3f)] public float missPoseDuration = 1.6f;
        [Min(0.3f)] public float winPoseDuration = 2.4f;
        [Min(0.3f)] public float bigPoseDuration = 3.2f;
        [Min(0.1f)] public float betweenLotteryDelay = 0.35f;

        [Header("Video Pose Max Wait Cap (Seconds)")]
        [Tooltip("動画再生完了を待つ際の最大待機上限（ハズレ／中当たり／大当たり）")]
        [Min(1f)] public float missVideoMaxWait = 4.2f;
        [Min(1f)] public float mediumVideoMaxWait = 6.5f;
        [Min(1f)] public float bigVideoMaxWait = 10.5f;

        public LotteryTicket RollTicket()
        {
            int total = missWeight + smallWinWeight + mediumWinWeight + bigWinWeight + jpcTriggerWeight;
            if (total <= 0)
            {
                return CreateTicket(DanceOutcomeType.SmallWin);
            }

            int roll = Random.Range(0, total);
            if (roll < missWeight) return CreateTicket(DanceOutcomeType.Miss);
            roll -= missWeight;
            if (roll < smallWinWeight) return CreateTicket(DanceOutcomeType.SmallWin);
            roll -= smallWinWeight;
            if (roll < mediumWinWeight) return CreateTicket(DanceOutcomeType.MediumWin);
            roll -= mediumWinWeight;
            if (roll < bigWinWeight) return CreateTicket(DanceOutcomeType.BigWin);
            return CreateTicket(DanceOutcomeType.JpcTrigger);
        }

        public LotteryTicket CreateTicket(DanceOutcomeType outcome)
        {
            return outcome switch
            {
                DanceOutcomeType.Miss => new LotteryTicket
                {
                    Outcome = outcome,
                    SeedColor = Random.value < 0.15f ? ReserveSeedColor.Blue : ReserveSeedColor.Normal,
                    PayoutCoins = 0,
                    CostumeLevel = 0,
                    PoseLabel = Random.value < 0.5f ? "転ぶ (0枚)" : "居眠り (0枚)"
                },
                DanceOutcomeType.SmallWin => new LotteryTicket
                {
                    Outcome = outcome,
                    SeedColor = Random.value < 0.45f ? ReserveSeedColor.Blue : ReserveSeedColor.Normal,
                    PayoutCoins = smallWinCoins,
                    CostumeLevel = Random.value < 0.25f ? 1 : 0,
                    PoseLabel = Random.value < 0.5f ? $"立ち上がり (+{smallWinCoins}枚)" : $"毛づくろい (+{smallWinCoins}枚)"
                },
                DanceOutcomeType.MediumWin => new LotteryTicket
                {
                    Outcome = outcome,
                    SeedColor = Random.value < 0.55f ? ReserveSeedColor.Red : ReserveSeedColor.Blue,
                    PayoutCoins = mediumWinCoins,
                    CostumeLevel = 1,
                    PoseLabel = Random.value < 0.5f ? $"頬袋パンパン (+{mediumWinCoins}枚)" : $"種もぐもぐ (+{mediumWinCoins}枚)"
                },
                DanceOutcomeType.BigWin => new LotteryTicket
                {
                    Outcome = outcome,
                    SeedColor = Random.value < 0.35f ? ReserveSeedColor.Rainbow : ReserveSeedColor.Red,
                    PayoutCoins = bigWinCoins,
                    CostumeLevel = 2,
                    PoseLabel = $"大当たり！バック転 (+{bigWinCoins}枚)"
                },
                DanceOutcomeType.JpcTrigger => new LotteryTicket
                {
                    Outcome = outcome,
                    SeedColor = ReserveSeedColor.Rainbow,
                    PayoutCoins = jpcPlaceholderCoins,
                    CostumeLevel = 2,
                    PoseLabel = $"JPC突入！黄金ポーズ (+{jpcPlaceholderCoins}枚・仮)"
                },
                _ => new LotteryTicket
                {
                    Outcome = DanceOutcomeType.Miss,
                    SeedColor = ReserveSeedColor.Normal,
                    PayoutCoins = 0,
                    CostumeLevel = 0,
                    PoseLabel = "転ぶ (0枚)"
                }
            };
        }
    }
}
