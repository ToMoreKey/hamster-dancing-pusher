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
        [Min(0.3f)] public float missDanceDuration = 3.5f;
        [Min(0.3f)] public float winDanceDuration = 4.5f;
        [Min(0.3f)] public float bigDanceDuration = 5.5f;
        [Min(0.3f)] public float missPoseDuration = 2.0f;
        [Min(0.3f)] public float winPoseDuration = 3.0f;
        [Min(0.3f)] public float bigPoseDuration = 4.0f;
        [Min(0.1f)] public float betweenLotteryDelay = 0.35f;

        [Header("Video Pose Max Wait Cap (Seconds)")]
        [Tooltip("動画再生完了を待つ際の最大待機上限（ハズレ／中当たり／大当たり）")]
        [Min(1f)] public float missVideoMaxWait = 4.5f;
        [Min(1f)] public float mediumVideoMaxWait = 7.0f;
        [Min(1f)] public float bigVideoMaxWait = 10.5f;

        public LotteryTicket RollTicket(bool feverBoost = false)
        {
            int effMiss = feverBoost ? Mathf.Max(1, missWeight / 2) : missWeight;
            int effSmall = smallWinWeight;
            int effMed = feverBoost ? Mathf.RoundToInt(mediumWinWeight * 1.7f) : mediumWinWeight;
            int effBig = feverBoost ? Mathf.RoundToInt(bigWinWeight * 2.0f) : bigWinWeight;
            int effJpc = feverBoost ? Mathf.RoundToInt(jpcTriggerWeight * 2.2f) : jpcTriggerWeight;

            int total = effMiss + effSmall + effMed + effBig + effJpc;
            if (total <= 0)
            {
                return CreateTicket(DanceOutcomeType.SmallWin);
            }

            int roll = Random.Range(0, total);
            if (roll < effMiss) return CreateTicket(DanceOutcomeType.Miss);
            roll -= effMiss;
            if (roll < effSmall) return CreateTicket(DanceOutcomeType.SmallWin);
            roll -= effSmall;
            if (roll < effMed) return CreateTicket(DanceOutcomeType.MediumWin);
            roll -= effMed;
            if (roll < effBig) return CreateTicket(DanceOutcomeType.BigWin);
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
                    PoseLabel = $"大当たり！空中くるりんジャンプ (+{bigWinCoins}枚)"
                },
                DanceOutcomeType.JpcTrigger => new LotteryTicket
                {
                    Outcome = outcome,
                    SeedColor = ReserveSeedColor.Rainbow,
                    PayoutCoins = jpcPlaceholderCoins,
                    CostumeLevel = 2,
                    PoseLabel = "JPC突入！収穫ラッシュ！"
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
