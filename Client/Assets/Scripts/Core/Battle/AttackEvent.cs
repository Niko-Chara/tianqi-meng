using Tianqi.Core.Grid;

namespace Tianqi.Core.Battle
{
    /// <summary>
    /// 一次落地的攻击结果，给表现层做特效用。
    /// 规则层只记录发生了什么，不关心怎么画。
    /// </summary>
    public sealed class AttackEvent
    {
        public int AttackerId;
        public int TargetId;

        /// <summary>伤害来源格，爆炸时是爆炸中心</summary>
        public GridPos From;

        /// <summary>目标的格子</summary>
        public GridPos To;

        /// <summary>实际结算的伤害</summary>
        public int Damage;

        /// <summary>落点格的伤害标签</summary>
        public DamageTag Tag;

        /// <summary>被格挡挡下了</summary>
        public bool Blocked;

        /// <summary>目标这一下没了</summary>
        public bool Killed;

        /// <summary>护盾吸收了多少</summary>
        public int ShieldAbsorbed;
    }
}
