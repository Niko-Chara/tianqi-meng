using Tianqi.Core.Grid;

namespace Tianqi.Core.Battle
{
    /// <summary>
    /// 放置物的静态定义。暗器、陷阱、角色技能都复用这一套，
    /// 差别只在放置范围、触发范围、触发时机和触发后的攻击。
    /// </summary>
    public sealed class PlacableDef
    {
        public string Id;
        public string Name;

        /// <summary>放置范围，从角色算起的切比雪夫距离</summary>
        public int PlaceRange = 1;

        /// <summary>触发范围，从放置点算起的切比雪夫距离</summary>
        public int TriggerRange = 1;

        /// <summary>放置当轮就武装，否则等到下一轮</summary>
        public bool ImmediateTrigger;

        /// <summary>触发时打出的攻击</summary>
        public AttackProfile Attack;

        /// <summary>最多触发几次</summary>
        public int MaxTriggers = 1;

        /// <summary>存在轮数，0 表示不按轮数过期</summary>
        public int LifetimeRounds;
    }

    /// <summary>场上一个放置物实例</summary>
    public sealed class Placable
    {
        public PlacableDef Def;
        public Combatant Owner;
        public GridPos Pos;

        /// <summary>放置时的伤害快照。主人之后面板变化不会改这一项</summary>
        public int BaseDamage;

        /// <summary>额外加成，特殊机制可以调它，不碰快照</summary>
        public int BonusDamage;

        /// <summary>触发时实际使用的伤害</summary>
        public int Damage => BaseDamage + BonusDamage;

        /// <summary>放置时的朝向，触发攻击沿用</summary>
        public Facing Facing;

        public int TriggersLeft;
        public int RoundsLeft;

        /// <summary>是否已武装。延迟型要等下一轮</summary>
        public bool Armed;

        public int CastRound;
    }
}
