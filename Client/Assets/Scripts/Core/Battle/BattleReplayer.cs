using System;
using System.Collections.Generic;

namespace Tianqi.Core.Battle
{
    /// <summary>
    /// 按输入记录重放一局。
    /// 要求初始状态和原局一致，且规则里没有随机数。
    /// 联机的断线重连、观战、复盘都走这条路。
    /// </summary>
    public static class BattleReplayer
    {
        public static void Replay(IEnumerable<RoundRecord> history, BattleState state, Action<string> log)
        {
            if (history == null || state == null) return;

            foreach (var record in history)
            {
                if (record == null) continue;

                // 拼刀平手等稳定伪随机会用到回合数，重放前按记录对回去
                state.BigRound = record.BigRound;
                state.SmallRound = record.SmallRound;
                state.ActionRound = record.ActionRound;

                // 记录里存的是原局的对象引用，重放时要映射到本局对应的角色
                var remapped = new List<PlannedAction>();
                foreach (var a in record.Actions)
                {
                    if (a == null || a.Actor == null) continue;

                    var actor = state.Alive(a.Actor.Id);
                    if (actor == null) continue;

                    remapped.Add(new PlannedAction
                    {
                        Actor = actor,
                        Card = a.Card,
                        Facing = a.Facing,
                        TargetCell = a.TargetCell,
                        Priority = a.Priority,
                        IsExtra = a.IsExtra,
                        LockedDamage = a.LockedDamage,
                        FromSecondZone = a.FromSecondZone
                    });
                }

                var result = ActionRoundResolver.Resolve(state, remapped, record.ActionRound);
                if (log == null) continue;

                foreach (var line in result.Log) log(line);
            }
        }
    }
}
