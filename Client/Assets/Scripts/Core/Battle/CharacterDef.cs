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

        /// <summary>
        /// 角色特性声明：允许斜向移动。
        /// 默认只能上下左右走，斜走必须由角色或那张牌明确声明
        /// </summary>
        public bool AllowsDiagonalMove;

        /// <summary>
        /// 角色特性声明：允许斜向攻击。
        /// 攻击方向默认只有上下左右四个；斜向攻击属于特殊机制，要明确声明才开
        /// </summary>
        public bool AllowsDiagonalAttack;

        /// <summary>技能池，三选二</summary>
        public CardDef[] SkillPool = new CardDef[0];

        /// <summary>
        /// 这个角色专属的情感牌池。情感升级时从这里按正负比例抽候选。
        /// 每张牌自带 Emotion 和 MinEmotion，别人拿不到
        /// </summary>
        public CardDef[] EmotionPool = new CardDef[0];

        public override string ToString() => Name;
    }
}
