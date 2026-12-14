using System.Collections.Generic;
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
