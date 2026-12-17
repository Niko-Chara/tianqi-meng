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
            UsesFacing = true,
            IsBasic = true
        };

        public static readonly CardDef Attack = new CardDef
        {
            Id = "attack",
            Name = "攻击",
            Kind = CardKind.Attack,
            SpeedCost = 1,
            SlotPatterns = new[] { SlotMask.S2, SlotMask.S4 },
            UsesFacing = true,
            IsBasic = true
        };

        public static readonly CardDef Block = new CardDef
        {
            Id = "block",
            Name = "格挡",
            Kind = CardKind.Block,
            SpeedCost = 2,
            // 占两格：2+3 或 4+3，先试 2 再试 4
            SlotPatterns = new[] { SlotMask.S2 | SlotMask.S3, SlotMask.S3 | SlotMask.S4 },
            UsesFacing = true,
            IsBasic = true
        };

        public static readonly CardDef Rest = new CardDef
        {
            Id = "rest",
            Name = "稍息",
            Kind = CardKind.Rest,
            SpeedCost = 0,
            SlotPatterns = new SlotMask[0],
            UsesFacing = false,
            IsBasic = true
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

        /// <summary>每小回合固定进一区的基础牌数量：攻击 2、格挡、稍息、移动若干</summary>
        public static int BasicHandSize(int moveCards)
        {
            int moves = moveCards > 0 ? moveCards : 1;
            return 4 + moves;
        }

        /// <summary>按固定顺序给出基础牌：攻击×2、格挡、稍息、移动。顺序就是一区最左边的顺序</summary>
        public static CardDef[] BasicHand(int moveCards)
        {
            int moves = moveCards > 0 ? moveCards : 1;
            var cards = new CardDef[4 + moves];
            cards[0] = Attack;
            cards[1] = Attack;
            cards[2] = Block;
            cards[3] = Rest;
            for (int i = 0; i < moves; i++) cards[4 + i] = Move;
            return cards;
        }
    }
}
