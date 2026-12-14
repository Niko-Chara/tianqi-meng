using System.Collections.Generic;
using Tianqi.Core.Cards;
using Tianqi.Core.Grid;

namespace Tianqi.Core.Battle
{
    /// <summary>对局状态</summary>
    public sealed class BattleState
    {
        public readonly GridMap Map;

        private readonly List<Combatant> _combatants = new List<Combatant>();

        public IReadOnlyList<Combatant> Combatants => _combatants;

        /// <summary>第几个大回合，从 1 开始</summary>
        public int BigRound = 1;

        /// <summary>第几个小回合，1..5</summary>
        public int SmallRound = 1;

        /// <summary>当前行动轮，从 1 开始</summary>
        public int ActionRound = 1;

        public BattleState(GridMap map)
        {
            Map = map;
        }

        /// <summary>场上所有放置物</summary>
        public readonly List<Placable> Placables = new List<Placable>();

        /// <summary>每人最多同时放几个，超了顶掉最旧的</summary>
        public int MaxPlacablesPerOwner = 4;

        /// <summary>检查放置物触发，返回下一轮要执行的触发攻击</summary>
        public List<PlannedAction> CheckTriggers(int actionRound)
        {
            var triggered = new List<PlannedAction>();

            for (int i = Placables.Count - 1; i >= 0; i--)
            {
                var p = Placables[i];

                if (p.Owner == null || !p.Owner.Alive)
                {
                    Placables.RemoveAt(i);
                    continue;
                }

                if (!p.Armed)
                {
                    if (p.Def.ImmediateTrigger || actionRound > p.CastRound) p.Armed = true;
                    else continue;
                }

                // 触发范围内有没有敌人
                Combatant victim = null;
                for (int k = 0; k < _combatants.Count; k++)
                {
                    var c = _combatants[k];
                    if (!c.Alive || c.Id == p.Owner.Id) continue;
                    if (p.Pos.ChebyshevDistance(c.Pos) <= p.Def.TriggerRange)
                    {
                        victim = c;
                        break;
                    }
                }

                if (victim == null) continue;

                triggered.Add(new PlannedAction
                {
                    Actor = p.Owner,
                    Card = new CardDef
                    {
                        Id = "triggered_" + p.Def.Id,
                        Name = p.Def.Name + " 触发",
                        Kind = CardKind.Attack,
                        SpeedCost = 0,
                        TakesActionRound = false,
                        OwnAttack = p.Def.Attack,
                        UsesFacing = false
                    },
                    Facing = p.Facing,
                    TargetCell = p.Pos,
                    Priority = ActionPriority.TriggeredAttack,
                    IsExtra = true,
                    LockedDamage = p.Damage
                });

                p.TriggersLeft--;
                if (p.TriggersLeft <= 0) Placables.RemoveAt(i);
            }

            return triggered;
        }

        public void Add(Combatant c) => _combatants.Add(c);

        public Combatant At(GridPos pos)
        {
            for (int i = 0; i < _combatants.Count; i++)
            {
                var c = _combatants[i];
                if (c.Alive && c.Pos == pos) return c;
            }
            return null;
        }

        public bool IsFree(GridPos pos) => Map.IsWalkable(pos) && At(pos) == null;

        public Combatant Alive(int id)
        {
            for (int i = 0; i < _combatants.Count; i++)
                if (_combatants[i].Id == id) return _combatants[i];
            return null;
        }

        /// <summary>还有人活着就不算结束</summary>
        public int AliveCount()
        {
            int n = 0;
            for (int i = 0; i < _combatants.Count; i++)
                if (_combatants[i].Alive) n++;
            return n;
        }

        public bool IsOver => AliveCount() <= 1;
    }
}
