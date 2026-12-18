namespace HamsterPusher.Lottery
{
    public enum DanceOutcomeType
    {
        Miss,
        SmallWin,
        MediumWin,
        BigWin,
        JpcTrigger
    }

    public enum ReserveSeedColor
    {
        Normal,
        Blue,
        Red,
        Rainbow
    }

    public struct LotteryTicket
    {
        public DanceOutcomeType Outcome;
        public ReserveSeedColor SeedColor;
        public int PayoutCoins;
        public int CostumeLevel; // 0: Normal, 1: Sunglasses, 2: Crown
        public string PoseLabel;
    }
}
