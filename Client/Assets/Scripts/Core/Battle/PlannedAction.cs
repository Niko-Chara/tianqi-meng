using Tianqi.Core.Cards;
using Tianqi.Core.Grid;

namespace Tianqi.Core.Battle
{
    /// <summary>预付款的一个动作。小回合开始前先锁好，逐行动轮揭示</summary>
    public sealed class PlannedAction
    {
        public Combatant Actor;
        public CardDef Card;

        /// <summary>打牌时给的朝向</summary>
        public Facing Facing = Facing.Up;

        /// <summary>指定格子的攻击用，比如法师</summary>
        public GridPos TargetCell = GridPos.Invalid;

        public ActionPriority Priority = ActionPriority.Attack;

        /// <summary>这张牌实际占掉的槽位，撤销时要按原样退回去</summary>
        public SlotMask TakenSlots = SlotMask.None;

        /// <summary>这张牌是从二区打出的；撤销时退回二区，不能塞回一区</summary>
        public bool FromSecondZone;

        /// <summary>弹反产生的额外动作，不占正常排程</summary>
        public bool IsExtra;

        /// <summary>锁死的伤害，小于 0 表示按当前面板算。放置物触发用这个</summary>
        public int LockedDamage = -1;

        public override string ToString()
            => $"{Actor} -> {Card?.Name} [{Priority}] 朝向 {Facing}";
    }
}
