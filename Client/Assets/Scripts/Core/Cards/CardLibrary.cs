namespace Tianqi.Core.Cards
{
    /// <summary>基础手牌定义。数值改动都集中在这一处</summary>
    public static class CardLibrary
    {
        public static readonly CardDef Move = new CardDef
        {
            Id = "move",
            Name = "移动",
            Kind = CardKind.Move,
            SpeedCost = 1,
            // 不占槽：战士这类角色一回合会拿到两张移动牌，
            // 如果移动也吃槽位，第二张就永远打不出去
            SlotPatterns = new SlotMask[0],
            UsesFacing = true
        };

        public static readonly CardDef Attack = new CardDef
        {
            Id = "attack",
            Name = "攻击",
            Kind = CardKind.Attack,
            SpeedCost = 1,
            SlotPatterns = new[] { SlotMask.S2, SlotMask.S4 },
            UsesFacing = true
        };

        public static readonly CardDef Block = new CardDef
        {
            Id = "block",
            Name = "格挡",
            Kind = CardKind.Block,
            SpeedCost = 2,
            // 占两格：2+3 或 4+3，先试 2 再试 4
            SlotPatterns = new[] { SlotMask.S2 | SlotMask.S3, SlotMask.S3 | SlotMask.S4 },
            UsesFacing = true
        };

        public static readonly CardDef Rest = new CardDef
        {
            Id = "rest",
            Name = "稍息",
            Kind = CardKind.Rest,
            SpeedCost = 0,
            SlotPatterns = new SlotMask[0],
            UsesFacing = false
        };

        /// <summary>弹反用的一次免费攻击，不占槽不耗速</summary>
        public static readonly CardDef Counter = new CardDef
        {
            Id = "counter",
            Name = "弹反",
            Kind = CardKind.Attack,
            SpeedCost = 0,
            SlotPatterns = new SlotMask[0],
            UsesFacing = true
        };
    }
}
