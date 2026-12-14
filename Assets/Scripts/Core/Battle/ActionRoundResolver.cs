using System.Collections.Generic;
using System.Linq;
using Tianqi.Core.Cards;
using Tianqi.Core.Grid;

namespace Tianqi.Core.Battle
{
    /// <summary>一个行动轮的结算产出</summary>
    public sealed class RoundResult
    {
        public readonly List<string> Log = new List<string>();

        /// <summary>弹反产生的额外动作，由外层插到下一轮开头</summary>
        public readonly List<PlannedAction> ExtraActions = new List<PlannedAction>();

        /// <summary>本行动轮无敌的单位，格挡成功当轮生效</summary>
        public readonly HashSet<int> Immune = new HashSet<int>();
    }

    /// <summary>
    /// 行动轮结算。
    /// 目前按「优先级 → 单位 Id」定序逐条结算。
    /// TODO 真正的同档同时结算要等拼刀接进来，届时攻击桶需要先收集再两两配对
    /// </summary>
    public static class ActionRoundResolver
    {
        public static RoundResult Resolve(BattleState state, IEnumerable<PlannedAction> actions, int actionRound)
        {
            var result = new RoundResult();

            var sorted = actions
                .Where(a => a != null && a.Actor != null && a.Card != null)
                .OrderBy(a => (int)a.Priority)
                .ThenBy(a => a.Actor.Id)
                .ToList();

            foreach (var action in sorted)
            {
                if (!action.Actor.Alive) continue;

                switch (action.Priority)
                {
                    case ActionPriority.TriggeredAttack:
                        ResolveAttack(state, action, actionRound, true, result);
                        break;
                    case ActionPriority.Block:
                        ResolveBlock(action, actionRound, result);
                        break;
                    case ActionPriority.Move:
                        ResolveMove(state, action, result);
                        break;
                    case ActionPriority.Place:
                        result.Log.Add($"{action.Actor} 放置暗器（机制未实现）");
                        break;
                    case ActionPriority.Attack:
                        ResolveAttack(state, action, actionRound, false, result);
                        break;
                }
            }

            return result;
        }

        private static void ResolveBlock(PlannedAction action, int actionRound, RoundResult result)
        {
            var c = action.Actor;
            c.IsBlocking = true;
            c.BlockFacing = action.Facing;
            c.BlockCastRound = actionRound;
            c.Facing = action.Facing;
            result.Log.Add($"{c} 举盾，朝向 {action.Facing}");
        }

        private static void ResolveMove(BattleState state, PlannedAction action, RoundResult result)
        {
            var c = action.Actor;
            c.IsBlocking = false; // 自己一旦行动，格挡结束
            Directions.ToOffset(action.Facing, out int dx, out int dy);
            var dst = c.Pos.Offset(dx, dy);

            if (!state.Map.IsWalkable(dst))
            {
                result.Log.Add($"{c} 想移动到 {dst}，出界或有地形阻挡");
                return;
            }
            if (state.At(dst) != null)
            {
                result.Log.Add($"{c} 想移动到 {dst}，被占住");
                return;
            }

            var from = c.Pos;
            c.Pos = dst;
            c.Facing = action.Facing;
            result.Log.Add($"{c} 从 {from} 移动到 {dst}");
        }

        private static void ResolveAttack(BattleState state, PlannedAction action, int actionRound, bool pierceBlock, RoundResult result)
        {
            var actor = action.Actor;
            actor.IsBlocking = false; // 自己一旦行动，格挡结束
            var profile = action.Card.OwnAttack ?? actor.Def.BasicAttack;
            if (profile == null)
            {
                result.Log.Add($"{actor} 没有攻击数据");
                return;
            }

            if (profile.RequiresFacing && action.Card.UsesFacing) actor.Facing = action.Facing;

            var cells = AttackResolver.ResolveShape(actor.Pos, actor.Facing, profile, state.Map);
            var hits = new List<KeyValuePair<Combatant, GridPos>>();

            foreach (var cell in cells)
            {
                var t = state.At(cell);
                if (t == null || t.Id == actor.Id) continue;
                hits.Add(new KeyValuePair<Combatant, GridPos>(t, cell));
                if (profile.Hit == HitPolicy.First) break;
            }

            if (hits.Count == 0)
            {
                result.Log.Add($"{actor} 攻击落空");
                return;
            }

            foreach (var hit in hits)
            {
                var target = hit.Key;
                var tag = AttackResolver.TagsFromOrigin(actor.Pos, hit.Value);
                int dmg = actor.Panel.Attack;

                if (result.Immune.Contains(target.Id))
                {
                    result.Log.Add($"{target} 本行动轮无敌，{actor} 的攻击落空");
                    continue;
                }

                if (!pierceBlock && target.IsBlocking && Directions.CanBlock(tag, target.BlockFacing))
                {
                    if (target.BlockCastRound == actionRound)
                    {
                        target.IsBlocking = false;
                        result.Immune.Add(target.Id);
                        result.Log.Add($"{target} 格挡成功，完全免伤并向 {actor} 弹反");

                        // 弹反：额外行动轮里 0 速攻击一次，方向指向攻击者
                        if (Directions.TryFromOffset(actor.Pos.X - target.Pos.X, actor.Pos.Y - target.Pos.Y, out var back))
                        {
                            result.ExtraActions.Add(new PlannedAction
                            {
                                Actor = target,
                                Card = CardLibrary.Counter,
                                Facing = back,
                                Priority = ActionPriority.Attack,
                                IsExtra = true
                            });
                        }
                        continue;
                    }

                    // 后续轮次：只对格挡方向减半
                    dmg = dmg / 2;
                    target.IsBlocking = false;
                    result.Log.Add($"{target} 格挡生效，伤害减半到 {dmg}");
                }

                ApplyDamage(target, dmg, result);
            }
        }

        private static void ApplyDamage(Combatant target, int dmg, RoundResult result)
        {
            if (dmg <= 0) return;

            target.Hp -= dmg;
            if (target.Hp <= 0)
            {
                target.Hp = 0;
                target.IsBlocking = false;
                result.Log.Add($"{target} 受到 {dmg} 点伤害，被击倒");
            }
            else
            {
                result.Log.Add($"{target} 受到 {dmg} 点伤害，剩余 {target.Hp}");
            }
        }
    }
}
