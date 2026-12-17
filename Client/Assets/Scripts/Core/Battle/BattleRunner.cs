using System;
using System.Collections.Generic;
using System.Linq;
using Tianqi.Core.Cards;

namespace Tianqi.Core.Battle
{
    /// <summary>
    /// 回合驱动。大回合 → 小回合 → 行动轮。
    /// 预付动作由外部提供（热座输入、AI 或联机客户端提交）。
    /// </summary>
    public sealed class BattleRunner
    {
        public readonly BattleState State;

        /// <summary>整局的输入记录，按行动轮追加</summary>
        public readonly List<RoundRecord> History = new List<RoundRecord>();

        private readonly Action<string> _log;

        public BattleRunner(BattleState state, Action<string> log)
        {
            State = state;
            _log = log ?? (_ => { });
        }

        /// <summary>
        /// 跑一个大回合。
        /// pickProvider 不给时默认自动领候选里的第一张；Unity 的玩家选牌走自己的界面，不走这里
        /// </summary>
        public void RunBigRound(
            Func<Combatant, int, IList<PlannedAction>> planProvider,
            int smallRounds = 5,
            Func<Combatant, IList<CardDef>, CardDef> pickProvider = null)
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

                if (State.IsOver) break;
                ResolveEmotionPicks(pickProvider);
            }

            State.BigRound++;
        }

        /// <summary>小回合结束后统一领情感牌。没有候选就留着待领，下次再试</summary>
        private void ResolveEmotionPicks(Func<Combatant, IList<CardDef>, CardDef> pickProvider)
        {
            for (int i = 0; i < State.Combatants.Count; i++)
            {
                var c = State.Combatants[i];
                if (!c.Alive) continue;

                int guard = 0;
                while (c.PendingEmotionCards > 0 && guard++ < 32)
                {
                    var offer = EmotionDeck.BuildOffer(c);
                    if (offer.Count == 0) break;

                    var pick = pickProvider != null ? pickProvider(c, offer) : offer[0];
                    if (!EmotionDeck.TryClaim(c, offer, pick)) break;

                    _log($"{c.Def.Name} 领了梦境牌「{pick.Name}」");
                }
            }
        }

        private void RunSmallRound(Dictionary<int, Queue<PlannedAction>> queues)
        {
            int round = 1;
            var pending = new List<PlannedAction>();

            while (!State.IsOver)
            {
                // 弹反、放置物触发，单独成一轮
                if (pending.Count > 0)
                {
                    State.ActionRound = round;
                    _log($"--- 行动轮 {round}（额外） ---");
                    RecordRound(round, pending);

                    var extra = ActionRoundResolver.Resolve(State, pending, round);
                    foreach (var line in extra.Log) _log("  " + line);

                    pending = new List<PlannedAction>();
                    pending.AddRange(extra.ExtraActions);
                    pending.AddRange(State.CheckTriggers(round));

                    round++;
                    continue;
                }

                if (!queues.Values.Any(q => q.Count > 0))
                {
                    // 队列空了也要给放置物一次触发机会
                    var late = State.CheckTriggers(round);
                    if (late.Count == 0) break;
                    pending.AddRange(late);
                    continue;
                }

                State.ActionRound = round;

                var actions = new List<PlannedAction>();
                foreach (var q in queues.Values)
                {
                    if (q.Count > 0) actions.Add(q.Dequeue());
                }

                if (actions.Count == 0) break;

                _log($"--- 行动轮 {round} ---");
                RecordRound(round, actions);

                var result = ActionRoundResolver.Resolve(State, actions, round);
                foreach (var line in result.Log) _log("  " + line);

                // 弹反优先，其次才是放置物触发
                pending = new List<PlannedAction>();
                pending.AddRange(result.ExtraActions);
                pending.AddRange(State.CheckTriggers(round));

                round++;
            }
        }

        private void RecordRound(int actionRound, List<PlannedAction> actions)
        {
            var rec = new RoundRecord
            {
                BigRound = State.BigRound,
                SmallRound = State.SmallRound,
                ActionRound = actionRound
            };
            rec.Actions.AddRange(actions);
            History.Add(rec);
        }
    }
}
