using Tianqi.Core.Cards;

namespace Tianqi.Core.Battle
{
    /// <summary>角色静态定义</summary>
    public sealed class CharacterDef
    {
        public string Id;
        public string Name;
        public Stats BaseStats;

        /// <summary>角色的基础攻击。牌只负责「打一下」，形状和伤害都从这里来</summary>
        public AttackProfile BasicAttack;

        /// <summary>一张移动牌能走几格，默认 1。战士这类特性角色设为 2</summary>
        public int MoveDistance = 1;

        /// <summary>每小回合手牌里给几张移动牌</summary>
        public int MoveCards = 1;

        /// <summary>技能池，三选二</summary>
        public CardDef[] SkillPool = new CardDef[0];

        public override string ToString() => Name;
    }
}
