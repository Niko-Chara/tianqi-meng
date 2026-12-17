using System.Collections.Generic;

namespace Tianqi.Core.Battle
{
    /// <summary>状态三大类。疯狂独立，不算 debuff</summary>
    public enum StatusKind
    {
        Buff = 0,
        Debuff = 1,
        Madness = 2
    }

    /// <summary>状态对面板的修正。都是加算，百分比除外</summary>
    public struct StatMod
    {
        /// <summary>攻击伤害加成</summary>
        public int Attack;

        /// <summary>速度池加成，在大回合开头结算</summary>
        public int Speed;

        /// <summary>受伤百分比，100 表示正常</summary>
        public int DamageTakenPercent;

        public static StatMod None => new StatMod { DamageTakenPercent = 100 };
    }

    /// <summary>状态定义</summary>
    public sealed class StatusDef
    {
        public string Id;
        public string Name;
        public StatusKind Kind;

        /// <summary>持续小回合数，0 表示不自然消失</summary>
        public int Duration;

        /// <summary>最多叠几层</summary>
        public int MaxStacks = 1;

        public StatMod Mod = StatMod.None;

        public override string ToString() => Name;
    }

    /// <summary>挂在角色身上的状态实例</summary>
    public sealed class StatusInstance
    {
        public StatusDef Def;
        public int RoundsLeft;
        public int Stacks = 1;

        public override string ToString()
            => Stacks > 1 ? $"{Def.Name}x{Stacks}" : Def.Name;
    }
}
