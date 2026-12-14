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

        /// <summary>技能池，三选二</summary>
        public CardDef[] SkillPool = new CardDef[0];

        public override string ToString() => Name;
    }
}
