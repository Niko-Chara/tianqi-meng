using System.Collections.Generic;
using Tianqi.Core.Battle;
using Tianqi.Core.Cards;
using Tianqi.Core.Grid;

namespace Tianqi.ConsoleApp
{
    /// <summary>简单的对手策略。能打就打，打不到就靠近</summary>
    internal static class SimpleAi
    {
        public static IList<PlannedAction> Plan(BattleState state, Combatant self, Combatant enemy)
        {
            var list = new List<PlannedAction>();
            if (!self.Alive || !enemy.Alive) return list;

            var profile = self.Def.BasicAttack;

            // 优先找到能打到敌人的朝向
            if (TryFindFiringDirection(state, self, enemy, profile, out var fireDir))
            {
                AddCard(list, self, CardLibrary.Attack, fireDir);
                AddCard(list, self, CardLibrary.Attack, fireDir);
                return list;
            }

            // 打不到就朝敌人走
            if (Directions.TryFromOffset(enemy.Pos.X - self.Pos.X, enemy.Pos.Y - self.Pos.Y, out var moveDir))
            {
                AddCard(list, self, CardLibrary.Move, moveDir);
                AddCard(list, self, CardLibrary.Move, moveDir);
            }

            return list;
        }

        private static bool TryFindFiringDirection(
            BattleState state, Combatant self, Combatant enemy, AttackProfile profile, out Facing dir)
        {
            // 直线类优先试正对方向，其余八向全扫
            if (Directions.TryFromOffset(enemy.Pos.X - self.Pos.X, enemy.Pos.Y - self.Pos.Y, out var direct))
            {
                var cells = AttackResolver.ResolveShape(self.Pos, direct, profile, state.Map);
                if (Covers(cells, enemy.Pos))
                {
                    dir = direct;
                    return true;
                }
            }

            for (int i = 0; i < 8; i++)
            {
                var f = (Facing)i;
                var cells = AttackResolver.ResolveShape(self.Pos, f, profile, state.Map);
                var hit = false;
                for (int k = 0; k < cells.Count; k++)
                {
                    if (cells[k] == enemy.Pos) { hit = true; break; }
                }
                if (hit)
                {
                    dir = f;
                    return true;
                }
            }

            dir = Facing.Up;
            return false;
        }

        private static bool Covers(List<GridPos> cells, GridPos target)
        {
            for (int i = 0; i < cells.Count; i++)
                if (cells[i] == target) return true;
            return false;
        }

        private static bool AddCard(List<PlannedAction> list, Combatant c, CardDef card, Facing facing)
        {
            if (!c.CanPaySpeed(card.SpeedCost)) return false;
            if (!c.TakeFromHand(card)) return false;

            if (!c.TryReserveSlots(card, out _))
            {
                c.Hand.Add(card);
                return false;
            }

            c.SpeedLeft -= card.SpeedCost;
            c.PutOnCooldown(card);

            list.Add(new PlannedAction
            {
                Actor = c,
                Card = card,
                Facing = facing,
                Priority = CardPriority.Of(card)
            });

            return true;
        }
    }
}
