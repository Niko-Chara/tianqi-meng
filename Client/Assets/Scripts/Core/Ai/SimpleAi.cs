using System.Collections.Generic;
using Tianqi.Core.Battle;
using Tianqi.Core.Cards;
using Tianqi.Core.Grid;

namespace Tianqi.Core.Ai
{
    /// <summary>
    /// 简单对手策略：能打就打，打不到就朝目标走。
    /// 预判到要挨打会举盾（朝敌人方向），偶尔先稍息把行动推后一轮错开预判。
    /// Unity 和控制台共用。
    /// </summary>
    public static class SimpleAi
    {
        public static IList<PlannedAction> Plan(BattleState state, Combatant self, Combatant enemy)
        {
            var list = new List<PlannedAction>();
            if (state == null || self == null || !self.Alive) return list;
            if (enemy == null || !enemy.Alive) return list;

            int salt = Salt(state, self);

            // 先看敌人这一轮能不能打到自己，能打到就预判会被打
            bool threatened = TryFindFiringDirection(state, enemy, self, enemy.Def.BasicAttack, out _);

            Facing guardDir = self.Facing;
            bool canFaceEnemy = Directions.TryFromOffset(
                enemy.Pos.X - self.Pos.X, enemy.Pos.Y - self.Pos.Y, out guardDir);

            // 格挡只能朝四个正方向，斜着对着敌人时吸到最近的正方向
            if (canFaceEnemy && !Directions.IsOrthogonal(guardDir))
            {
                guardDir = Directions.SnapToOrthogonal(
                    enemy.Pos.X - self.Pos.X, enemy.Pos.Y - self.Pos.Y, self.Facing);
            }

            // 预判会被打就举盾，朝敌人那个方向。不是每次都挡，留一点不确定性
            if (threatened && canFaceEnemy
                && self.Hand.Contains(CardLibrary.Block)
                && salt % 5 != 0)
            {
                AddCard(list, self, CardLibrary.Block, guardDir);
            }

            // 一区和二区的牌都能出：手牌里有能打到人的技能就先甩技能
            for (int pass = 0; pass < 2; pass++)
            {
                bool fromSecond = pass == 1;
                var zone = fromSecond ? self.SecondZone : self.Hand;
                bool planned = false;

                for (int i = 0; i < zone.Count; i++)
                {
                    var card = zone[i];
                    if (card == null || card.Kind != CardKind.Skill) continue;

                    var profile = card.OwnAttack;
                    if (profile == null) continue;
                    if (!self.CanPaySpeed(card.SpeedCost)) continue;
                    if (!TryFindFiringDirection(state, self, enemy, profile, out var skillDir,
                            card.AllowsDiagonalAttack || self.Def.AllowsDiagonalAttack)) continue;

                    if (AddCard(list, self, card, skillDir, null, fromSecond))
                    {
                        planned = true;
                        break;
                    }
                }

                if (planned) break;
            }

            // 梦境牌这类特殊攻击牌：能打到就先用一张，一区二区都算
            for (int pass = 0; pass < 2; pass++)
            {
                bool fromSecond = pass == 1;
                var zone = fromSecond ? self.SecondZone : self.Hand;
                bool planned = false;

                for (int i = 0; i < zone.Count; i++)
                {
                    var card = zone[i];
                    if (card == null || card.Kind != CardKind.Attack) continue;
                    if (card.IsBasic || card == CardLibrary.Counter) continue;

                    var attackProfile = card.OwnAttack ?? self.Def.BasicAttack;
                    if (attackProfile == null || !self.CanPaySpeed(card.SpeedCost)) continue;

                    if (!TryFindFiringDirection(state, self, enemy, attackProfile, out var dreamDir,
                            card.AllowsDiagonalAttack || self.Def.AllowsDiagonalAttack)) continue;

                    if (AddCard(list, self, card, dreamDir, null, fromSecond))
                    {
                        planned = true;
                        break;
                    }
                }

                if (planned) break;
            }

            var basic = self.Def.BasicAttack;

            if (TryFindFiringDirection(state, self, enemy, basic, out var fireDir,
                    self.Def.AllowsDiagonalAttack))
            {
                AddCard(list, self, CardLibrary.Attack, fireDir);
                AddCard(list, self, CardLibrary.Attack, fireDir);
            }
            else if (TryStepDirection(state, self, enemy, CardLibrary.Move, out var moveDir))
            {
                AddCard(list, self, CardLibrary.Move, moveDir);
                AddCard(list, self, CardLibrary.Move, moveDir);
            }

            // 偶尔先稍息，把后面的行动整体推后一轮，用来错开对手的预判。
            // 只有后面真有牌时才插，否则就等于什么都没做
            if (list.Count > 0
                && self.Hand.Contains(CardLibrary.Rest)
                && salt % 7 == 3)
            {
                var rest = new List<PlannedAction>();
                if (AddCard(rest, self, CardLibrary.Rest, self.Facing) && rest.Count > 0)
                    list.Insert(0, rest[0]);
            }

            return list;
        }

        /// <summary>
        /// 用回合数和血量凑一个确定的抖动值。
        /// 必须是确定的，回放才能复现同一套行为
        /// </summary>
        private static int Salt(BattleState state, Combatant self)
            => state.BigRound * 31 + state.SmallRound * 17 + self.Id * 7 + self.Hp * 3;

        /// <summary>
        /// 挑一个靠近敌人的方向。默认不能斜走，所以先补差距大的那个轴，
        /// 那个轴被挡住再试另一个轴
        /// </summary>
        private static bool TryStepDirection(BattleState state, Combatant self, Combatant enemy, CardDef card, out Facing dir)
        {
            dir = self.Facing;

            int dx = enemy.Pos.X - self.Pos.X;
            int dy = enemy.Pos.Y - self.Pos.Y;
            if (dx == 0 && dy == 0) return false;

            var horizontal = dx == 0 ? (Facing?)null : (dx > 0 ? Facing.Right : Facing.Left);
            var vertical = dy == 0 ? (Facing?)null : (dy > 0 ? Facing.Down : Facing.Up);

            var tries = System.Math.Abs(dx) >= System.Math.Abs(dy)
                ? new[] { horizontal, vertical }
                : new[] { vertical, horizontal };

            for (int i = 0; i < tries.Length; i++)
            {
                if (tries[i] == null) continue;
                if (CanStep(state, self, tries[i].Value)) { dir = tries[i].Value; return true; }
            }

            bool diagonalOk = (card != null && card.AllowsDiagonalMove) || self.Def.AllowsDiagonalMove;
            if (!diagonalOk) return false;

            // 声明过斜向的角色/牌，两个正交轴都被挡住时允许走斜线
            for (int i = 0; i < 8; i++)
            {
                var f = (Facing)i;
                if (Directions.IsOrthogonal(f)) continue;
                if (CanStep(state, self, f)) { dir = f; return true; }
            }

            return false;
        }

        private static bool CanStep(BattleState state, Combatant self, Facing facing)
        {
            Directions.ToOffset(facing, out int ox, out int oy);
            var next = self.Pos.Offset(ox, oy);
            return state.Map.IsWalkable(next) && state.At(next) == null;
        }

        /// <summary>把一张牌加入出牌列表，失败返回 false。fromSecondZone=true 时从二区拿</summary>
        public static bool AddCard(List<PlannedAction> list, Combatant c, CardDef card, Facing facing,
            GridPos? target = null, bool fromSecondZone = false)
        {
            if (list == null || c == null || card == null) return false;
            if (!c.CanPaySpeed(card.SpeedCost)) return false;
            if (!c.TakeFromZone(card, fromSecondZone)) return false;

            SlotMask taken;
            if (!c.TryReserveSlots(card, out taken))
            {
                c.PutBackCard(card, fromSecondZone);
                if (card.Kind == CardKind.Consumable) c.ConsumableLeft++;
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
                TakenSlots = taken,
                FromSecondZone = fromSecondZone
            });

            return true;
        }

        private static bool TryFindFiringDirection(
            BattleState state, Combatant self, Combatant enemy, AttackProfile profile, out Facing dir, bool allowDiagonal = false)
        {
            dir = Facing.Up;
            if (profile == null) return false;

            // 攻击方向只有上下左右四个，斜向要声明过才试
            if (Directions.TryFromOffset(enemy.Pos.X - self.Pos.X, enemy.Pos.Y - self.Pos.Y, out var direct)
                && (allowDiagonal || Directions.IsOrthogonal(direct)))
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
                if (!allowDiagonal && !Directions.IsOrthogonal(f)) continue;

                var cells = AttackResolver.ResolveShape(self.Pos, f, profile, state.Map);
                if (Covers(cells, enemy.Pos))
                {
                    dir = f;
                    return true;
                }
            }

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
