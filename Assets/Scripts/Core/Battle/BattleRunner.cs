using System;
using System.Collections.Generic;
using System.Linq;

namespace Tianqi.Core.Battle
{
    /// <summary>
    /// 回合驱动。大回合 → 小回合 → 行动轮。
    /// 预付动作由外部提供（热座输入、AI 或联机客户端提交）。
    /// </summary>
    public sealed class BattleRunner
    {
        public readonly BattleState State;

        private readonly Action<string> _log;

        public BattleRunner(BattleState state, Action<string> log)
        {
            State = state;
            _log = log ?? (_ => { });
        }

        /// <summary>跑一个大回合</summary>
        public void RunBigRound(Func<Combatant, int, IList<PlannedAction>> planProvider, int smallRounds = 5)
        {
            foreach (var c in State.Combatants) c.OnBigRoundStart();

            for (int sr = 1; sr <= smallRounds; sr++)
            {
                if (State.IsOver) break;

                State.SmallRound = sr;
                _log($"=== 大回合 {State.BigRound} 小回合 {sr} ===");

                foreach (var c in State.Combatants) c.OnSmallRoundStart();

                var queues = new Dictionary<int, Queue<PlannedAction>>();
                foreach (var c in State.Combatants.Where(x => x.Alive))
                {
                    var planned = planProvider(c, sr) ?? new List<PlannedAction>();
                    queues[c.Id] = new Queue<PlannedAction>(planned);
                }

                RunSmallRound(queues);
            }

            State.BigRound++;
        }

        private void RunSmallRound(Dictionary<int, Queue<PlannedAction>> queues)
        {
            int round = 1;
            var pending = new List<PlannedAction>();

            while (!State.IsOver)
            {
                // 弹反单独成一轮，该轮只有这张牌生效，不参与优先级排序
                if (pending.Count > 0)
                {
                    State.ActionRound = round;
                    _log($"--- 行动轮 {round}（弹反） ---");
                    var extra = ActionRoundResolver.Resolve(State, pending, round);
                    foreach (var line in extra.Log) _log("  " + line);
                    pending = extra.ExtraActions;
                    round++;
                    continue;
                }

                if (!queues.Values.Any(q => q.Count > 0)) break;

                State.ActionRound = round;

                var actions = new List<PlannedAction>();
                foreach (var q in queues.Values)
                {
                    if (q.Count > 0) actions.Add(q.Dequeue());
                }

                if (actions.Count == 0) break;

                _log($"--- 行动轮 {round} ---");
                var result = ActionRoundResolver.Resolve(State, actions, round);
                foreach (var line in result.Log) _log("  " + line);
                pending = result.ExtraActions;

                round++;
            }
        }
    }
}
