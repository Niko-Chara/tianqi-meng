using System.Collections.Generic;

namespace Tianqi.Core.Battle
{
    /// <summary>
    /// 一个行动轮的输入记录。回放、联机重连、复盘都靠它：
    /// 同样的初始状态 + 同样的输入序列，重跑一遍就是同一局。
    /// </summary>
    public sealed class RoundRecord
    {
        public int BigRound;
        public int SmallRound;
        public int ActionRound;

        /// <summary>该行动轮所有玩家提交的动作，按提交顺序</summary>
        public readonly List<PlannedAction> Actions = new List<PlannedAction>();

        public override string ToString()
            => $"B{BigRound} S{SmallRound} R{ActionRound} ({Actions.Count} 动作)";
    }
}
