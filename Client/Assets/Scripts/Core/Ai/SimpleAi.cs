using System.Collections.Generic;
using Tianqi.Core.Battle;
using Tianqi.Core.Cards;
using Tianqi.Core.Grid;

namespace Tianqi.Core.Ai
{
    /// <summary>简单对手策略：能打就打，打不到就朝目标走。Unity 和控制台共用</summary>
    public static class SimpleAi
    {
        public static IList<PlannedAction> Plan(BattleState state, Combatant self, Combatant enemy)
        {
            var list = new List<PlannedAction>();
            if (state == null || self == null || !self.Alive) return list;
            if (enemy == null || !enemy.Alive) return list;

            // 手牌里有能打到人的技能就先甩技能
            var skills = new List<CardDef>();
            for (int i = 0; i < self.Hand.Count; i++)
                if (self.Hand[i].Kind == CardKind.Skill) skills.Add(self.Hand[i]);

            for (int i = 0; i < skills.Count; i++)
            {
                var card = skills[i];
                var profile = card.OwnAttack;
                if (profile == null) continue;
                if (!self.CanPaySpeed(card.SpeedCost)) continue;
                if (!TryFindFiringDirection(state, self, enemy, profile, out var skillDir)) continue;

                if (AddCard(list, self, card, skillDir)) return list;
            }

            var basic = self.Def.BasicAttack;

            if (TryFindFiringDirection(state, self, enemy, basic, out var fireDir))
            {
                AddCard(list, self, CardLibrary.Attack, fireDir);
                AddCard(list, self, CardLibrary.Attack, fireDir);
                return list;
            }

            if (Directions.TryFromOffset(enemy.Pos.X - self.Pos.X, enemy.Pos.Y - self.Pos.Y, out var moveDir))
            {
                AddCard(list, self, CardLibrary.Move, moveDir);
                AddCard(list, self, CardLibrary.Move, moveDir);
            }

            return list;
        }

        /// <summary>把一张牌加入出牌列表，失败返回 false</summary>
        public static bool AddCard(List<PlannedAction> list, Combatant c, CardDef card, Facing facing, GridPos? target = null)
        {
            if (list == null || c == null || card == null) return false;
            if (!c.CanPaySpeed(card.SpeedCost)) return false;
            if (!c.TakeFromHand(card)) return false;

            SlotMask taken;
            if (!c.TryReserveSlots(card, out taken))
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
                TargetCell = target ?? GridPos.Invalid,
                Priority = CardPriority.Of(card),
                TakenSlots = taken
            });

            return true;
        }

        private static bool TryFindFiringDirection(
            BattleState state, Combatant self, Combatant enemy, AttackProfile profile, out Facing dir)
        {
            if (profile == null)
            {
                dir = Facing.Up;
                return false;
            }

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
                if (Covers(cells, enemy.Pos))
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
    }
}
