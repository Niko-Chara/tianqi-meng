using System;
using Tianqi.Core.Battle;

namespace Tianqi.Core.Cards
{
    /// <summary>四个槽位，一张牌可以占其中若干格</summary>
    [Flags]
    public enum SlotMask
    {
        None = 0,
        S1 = 1 << 0,
        S2 = 1 << 1,
        S3 = 1 << 2,
        S4 = 1 << 3
    }

    public enum CardKind
    {
        Move = 0,
        Attack = 1,
        Block = 2,
        Rest = 3,
        Skill = 4,
        Consumable = 5,
        Place = 6
    }

    /// <summary>卡牌定义。攻击的伤害、范围、类型不在这里，挂在角色身上</summary>
    public sealed class CardDef
    {
        public string Id;
        public string Name;
        public CardKind Kind;

        /// <summary>
        /// 基础牌。每个小回合固定补回，必须占一区最左边留给基础牌的位置。
        /// 只有攻击、格挡、稍息、移动这几种是基础牌
        /// </summary>
        public bool IsBasic;

        /// <summary>速度消耗</summary>
        public int SpeedCost;

        /// <summary>可选占位组合，按顺序尝试。空数组表示不占槽</summary>
        public SlotMask[] SlotPatterns = Array.Empty<SlotMask>();

        /// <summary>打出时是否要指定朝向</summary>
        public bool UsesFacing;

        /// <summary>冷却小回合数。0 表示无 CD</summary>
        public int Cooldown;

        /// <summary>是否占一个行动轮</summary>
        public bool TakesActionRound = true;

        /// <summary>技能牌可自带攻击数据，null 表示走角色那套</summary>
        public AttackProfile OwnAttack;

        /// <summary>这张牌造成的额外伤害，加在攻击伤害之上</summary>
        public int DamageBonus;

        /// <summary>打出时给自己挂的状态，用于增益类技能</summary>
        public StatusDef SelfStatus;

        /// <summary>打出后本小回合的攻击会冲到最远格</summary>
        public bool ChargesOnAttack;

        /// <summary>
        /// 这张牌声明允许斜向移动。
        /// 默认移动只能上下左右，斜走必须由角色特性或这张牌明确声明
        /// </summary>
        public bool AllowsDiagonalMove;

        /// <summary>
        /// 这张牌声明允许斜向攻击。
        /// 攻击方向默认只有上下左右四个；斜向攻击属于特殊机制，要明确声明才开
        /// </summary>
        public bool AllowsDiagonalAttack;

        /// <summary>放置类牌挂的放置物定义</summary>
        public PlacableDef Placable;

        /// <summary>属于哪一侧的情感牌。Neutral 表示不进情感池</summary>
        public EmotionTag Emotion = EmotionTag.Neutral;

        /// <summary>
        /// 拿到这张牌的门槛：对应那一侧的情感要够这个数。
        /// 正面牌看正面情感，负面牌看负面情感
        /// </summary>
        public int MinEmotion;

        /// <summary>是不是梦境牌。现在用「进了情感池」来判定，美梦和噩梦都算</summary>
        public bool IsDreamCard => Emotion != EmotionTag.Neutral;

        public override string ToString() => $"{Name}({Kind},{SpeedCost}速)";
    }
}
