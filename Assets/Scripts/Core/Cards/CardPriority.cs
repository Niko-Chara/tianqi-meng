using Tianqi.Core.Battle;

namespace Tianqi.Core.Cards
{
    /// <summary>卡牌在行动轮里的生效档位。放 Core 里，联机端也用同一套判定</summary>
    public static class CardPriority
    {
        public static ActionPriority Of(CardDef card)
        {
            if (card == null) return ActionPriority.Attack;

            switch (card.Kind)
            {
                case CardKind.Move:
                    return ActionPriority.Move;
                case CardKind.Block:
                    return ActionPriority.Block;
                case CardKind.Attack:
                    return ActionPriority.Attack;
                case CardKind.Place:
                    return ActionPriority.Place;
                case CardKind.Skill:
                    // 技能按它实际做的事归档
                    if (card.Placable != null) return ActionPriority.Place;
                    if (card.OwnAttack != null) return ActionPriority.Attack;
                    return ActionPriority.Move;
                case CardKind.Consumable:
                    if (card.Placable != null) return ActionPriority.Place;
                    if (card.OwnAttack != null) return ActionPriority.Attack;
                    return ActionPriority.Move;
                default:
                    return ActionPriority.Move;
            }
        }
    }
}
