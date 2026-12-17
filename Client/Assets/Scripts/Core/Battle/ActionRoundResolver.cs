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

        /// <summary>落地的攻击事件，供表现层做特效</summary>
        public readonly List<AttackEvent> Attacks = new List<AttackEvent>();

        /// <summary>弹反产生的额外动作，由外层插成单独一轮</summary>
        public readonly List<PlannedAction> ExtraActions = new List<PlannedAction>();

        /// <summary>本行动轮无敌的单位，格挡成功当轮生效</summary>
        public readonly HashSet<int> Immune = new HashSet<int>();
    }

    /// <summary>
    /// 行动轮结算。
    /// 攻击档不再逐条打，先收集成桶，两两配对解算（拼刀、精准攻击），再统一落地。
    /// 其余档位按优先级顺序执行。
    /// </summary>
    public static class ActionRoundResolver
    {
        /// <summary>桶里的一次攻击，配对阶段和落地阶段都用它</summary>
        private sealed class AttackInstance
        {
            public PlannedAction Action;
            public Combatant Actor;
            public AttackProfile Profile;
            public List<GridPos> Cells;
            public List<KeyValuePair<Combatant, GridPos>> Hits;
            public int Damage;

            /// <summary>弹道格序列，飞行物类才有</summary>
            public List<GridPos> Path;

            /// <summary>发射朝向，相撞判定用</summary>
            public Facing FacingDir;

            public bool IsProjectile;

            /// <summary>伤害来源格。爆炸时是爆炸中心</summary>
            public GridPos Origin;

            /// <summary>爆炸产生的范围攻击，不参与配对</summary>
            public bool IsExplosion;

            /// <summary>被拼刀或精准攻击化解</summary>
            public bool Nullified;

            /// <summary>拼刀判定用，被抵消的原因描述</summary>
            public string CancelReason;

            /// <summary>
            /// 命中时不记情感点。
            /// 触发攻击（放置物）先不算情感，后面做暗器/放置物专属规则时再补；
            /// 弹反后的反击、精准交互的后续命中也不另算普通命中
            /// </summary>
            public bool SuppressHitMood;
        }

        public static RoundResult Resolve(BattleState state, IEnumerable<PlannedAction> actions, int actionRound)
        {
            var result = new RoundResult();

            // 行动轮开始时的存活快照。攻击档按这个判定，
            // 保证同轮互殴不会因为结算顺序让后死的人少打一刀
            var aliveAtStart = new HashSet<int>();
            for (int i = 0; i < state.Combatants.Count; i++)
            {
                var c = state.Combatants[i];
                if (c.Alive) aliveAtStart.Add(c.Id);
            }

            var sorted = actions
                .Where(a => a != null && a.Actor != null && a.Card != null)
                .OrderBy(a => (int)a.Priority)
                .ThenBy(a => a.Actor.Id)
                .ToList();

            var bucket = new List<AttackInstance>();
            var moveActions = sorted
                .Where(a => a.Priority == ActionPriority.Move && a.Actor != null && a.Actor.Alive)
                .ToList();
            bool movesResolved = false;

            foreach (var action in sorted)
            {
                bool isAttackPhase = action.Priority == ActionPriority.Attack
                    || action.Priority == ActionPriority.TriggeredAttack;

                bool alive = isAttackPhase
                    ? aliveAtStart.Contains(action.Actor.Id)
                    : action.Actor.Alive;

                if (!alive) continue;

                switch (action.Priority)
                {
                    case ActionPriority.TriggeredAttack:
                    {
                        // 暗器触发，单独结算，不参与配对，穿透格挡
                        var inst = BuildAttack(state, action);
                        if (inst != null) LandAttack(state, inst, actionRound, true, result);
                        break;
                    }
                    case ActionPriority.Block:
                        ResolveBlock(action, actionRound, result);
                        break;
                    case ActionPriority.Move:
                        // 整档一起结算：按规则一起算终点，不能按编号一个个走
                        if (!movesResolved)
                        {
                            ResolveMoves(state, moveActions, actionRound, result);
                            movesResolved = true;
                        }
                        break;
                    case ActionPriority.Place:
                        ResolvePlace(state, action, actionRound, result);
                        break;
                    case ActionPriority.Attack:
                    {
                        // 攻击方向默认只有上下左右四个，斜向攻击要有声明
                        if (AttackUsesFacing(action) && !AttackFacingAllowed(action))
                        {
                            result.Log.Add($"{action.Actor} 想斜向 {action.Facing} 出{action.Card?.Name}，斜向攻击没被声明，这一下没出手");
                            break;
                        }

                        var inst = BuildAttack(state, action);
                        if (inst != null) bucket.Add(inst);
                        break;
                    }
                }
            }

            ResolveBucket(state, bucket, actionRound, result);
            return result;
        }

        // ---------------------------------------------------------------- 配对

        private static void ResolveBucket(BattleState state, List<AttackInstance> bucket, int actionRound, RoundResult result)
        {
            var explosions = new List<AttackInstance>();
            PairUp(state, bucket, explosions, actionRound);

            foreach (var atk in bucket)
            {
                if (atk.Nullified)
                {
                    result.Log.Add($"{atk.Actor} 的{atk.Profile.Kind}攻击被化解{(string.IsNullOrEmpty(atk.CancelReason) ? "" : "：" + atk.CancelReason)}");
                    continue;
                }
                LandAttack(state, atk, actionRound, false, result);
                if (atk.Actor.ChargeAttack) TryCharge(state, atk, result);
            }

            // 相撞引爆的爆炸在配对之后落地
            foreach (var ex in explosions)
            {
                result.Log.Add($"{ex.Actor} 的大型飞行物在 {ex.Origin} 爆炸");
                LandAttack(state, ex, actionRound, false, result);
            }
        }

        /// <summary>两两配对判定交互</summary>
        private static void PairUp(BattleState state, List<AttackInstance> bucket, List<AttackInstance> explosions, int actionRound)
        {
            for (int i = 0; i < bucket.Count; i++)
            {
                for (int j = i + 1; j < bucket.Count; j++)
                {
                    var a = bucket[i];
                    var b = bucket[j];
                    if (a.Nullified || b.Nullified) continue;
                    if (a.IsExplosion || b.IsExplosion) continue;

                    bool aMelee = a.Profile.Kind == AttackKind.Melee;
                    bool bMelee = b.Profile.Kind == AttackKind.Melee;
                    bool aSmall = a.Profile.Kind == AttackKind.SmallProjectile;
                    bool bSmall = b.Profile.Kind == AttackKind.SmallProjectile;

                    if (aMelee && bMelee)
                        Clash(a, b, state, actionRound);
                    else if (aMelee && bSmall)
                        PreciseAttack(b, a);
                    else if (bMelee && aSmall)
                        PreciseAttack(a, b);
                    else if (a.IsProjectile && b.IsProjectile)
                        ProjectileCollide(state, a, b, explosions);
                }
            }
        }

        /// <summary>
        /// 拼刀：双方都是近战，攻击范围相交，且相交格存在互为反向的方向标签。
        /// 情感：胜方+1美梦、败方+1噩梦；平手随机一方美梦+1、另一方噩梦+1。
        /// 胜方打中对手的命中点由 LandAttack 按命中事件再算；这里只记胜负本身
        /// </summary>
        private static void Clash(AttackInstance a, AttackInstance b, BattleState state, int actionRound)
        {
            if (!HasRelativeTags(a, b)) return;

            if (a.Damage > b.Damage)
            {
                b.Nullified = true;
                b.CancelReason = $"拼刀输给 {a.Actor}，伤害差 {a.Damage - b.Damage}";
                Mood(a.Actor, 1, 0);
                Mood(b.Actor, 0, 1);

                // 低者在高者范围内才吃差值
                if (Contains(a.Cells, b.Actor.Pos))
                {
                    a.Damage = a.Damage - b.Damage;
                }
            }
            else if (b.Damage > a.Damage)
            {
                a.Nullified = true;
                a.CancelReason = $"拼刀输给 {b.Actor}，伤害差 {b.Damage - a.Damage}";
                Mood(b.Actor, 1, 0);
                Mood(a.Actor, 0, 1);

                if (Contains(b.Cells, a.Actor.Pos))
                {
                    b.Damage = b.Damage - a.Damage;
                }
            }
            else
            {
                a.Nullified = true;
                b.Nullified = true;
                a.CancelReason = "拼刀平手，双方无事";
                b.CancelReason = "拼刀平手，双方无事";

                // 平手随机分：一方美梦、一方噩梦。用稳定伪随机，回放可复现
                bool aDreams = TieBreak(state, actionRound, a.Actor.Id) >= TieBreak(state, actionRound, b.Actor.Id);
                Mood(aDreams ? a.Actor : b.Actor, 1, 0);
                Mood(aDreams ? b.Actor : a.Actor, 0, 1);
            }
        }

        /// <summary>
        /// 精准攻击：近战迎击小型飞行物，同样看相交格的方向标签是否相对。
        /// 情感整段只算一次：近战赢/同伤 近战+1美梦、飞行物+1噩梦；近战输反过来。
        /// 后续谁命中都不再算普通命中
        /// </summary>
        private static void PreciseAttack(AttackInstance projectile, AttackInstance melee)
        {
            if (!HasRelativeTags(projectile, melee)) return;

            // 精准交互已经记过这一次，之后的命中不重复算命中情感
            projectile.SuppressHitMood = true;
            melee.SuppressHitMood = true;

            if (melee.Damage > projectile.Damage)
            {
                projectile.Nullified = true;
                projectile.CancelReason = $"被 {melee.Actor} 精准击落";
                Mood(melee.Actor, 1, 0);
                Mood(projectile.Actor, 0, 1);
            }
            else if (melee.Damage == projectile.Damage)
            {
                projectile.Nullified = true;
                melee.Nullified = true;
                projectile.CancelReason = "精准攻击同伤，无事发生";
                melee.CancelReason = "精准攻击同伤，无事发生";
                Mood(melee.Actor, 1, 0);
                Mood(projectile.Actor, 0, 1);
            }
            else
            {
                melee.Nullified = true;
                melee.CancelReason = $"迎击失败，被 {projectile.Actor} 的飞行物压制";
                Mood(projectile.Actor, 1, 0);
                Mood(melee.Actor, 0, 1);
            }
        }

        // ---------------------------------------------------------------- 落地

        private static void LandAttack(BattleState state, AttackInstance atk, int actionRound, bool pierceBlock, RoundResult result)
        {
            // 大型飞行物命中或飞到末端都会爆炸，爆炸点即攻击源
            if (atk.Profile.Kind == AttackKind.LargeProjectile && !atk.IsExplosion)
            {
                GridPos center = atk.Hits.Count > 0
                    ? atk.Hits[0].Value
                    : (atk.Path != null && atk.Path.Count > 0 ? atk.Path[atk.Path.Count - 1] : atk.Origin);

                result.Log.Add($"{atk.Actor} 的大型飞行物在 {center} 爆炸");
                LandAttack(state, MakeExplosion(state, atk, center), actionRound, false, result);
                return;
            }

            if (atk.Hits.Count == 0)
            {
                result.Log.Add(atk.IsExplosion ? $"{atk.Actor} 的爆炸没有波及任何人" : $"{atk.Actor} 攻击落空");
                return;
            }

            // 同一次攻击，攻击方的命中美梦只记一次；每个被命中目标各记一次噩梦
            bool attackerHitAwarded = false;

            foreach (var hit in atk.Hits)
            {
                var target = hit.Key;

                // 伤害标签和方向标签分开取。灰格先减半，再走格挡
                var damageTag = DamageTagAt(atk, hit.Value);
                var dirTag = TagsAt(atk, hit.Value);
                int dmg = atk.Damage;

                if (result.Immune.Contains(target.Id))
                {
                    result.Log.Add($"{target} 本行动轮无敌，{atk.Actor} 的攻击落空");
                    result.Attacks.Add(new AttackEvent
                    {
                        AttackerId = atk.Actor.Id,
                        TargetId = target.Id,
                        From = atk.Origin,
                        To = hit.Value,
                        Damage = 0,
                        Tag = damageTag,
                        Blocked = true
                    });
                    continue;
                }

                if (damageTag == DamageTag.Gray)
                {
                    dmg /= 2;
                    result.Log.Add($"{target} 所在格是灰色标签，伤害减半到 {dmg}");
                }

                // 灰格和各类加成先算完，格挡最后减半
                int damagePct = target.DamageTakenPercent;
                if (damagePct != 100) dmg = dmg * damagePct / 100;

                // 触发后攻击穿透格挡，格挡不断；普通攻击没对上就把格挡破掉
                if (!pierceBlock && target.IsBlocking)
                {
                    bool matched = damageTag != DamageTag.Red
                        && Directions.CanBlock(dirTag, target.BlockFacing);

                    if (matched)
                    {
                        if (target.BlockCastRound == actionRound)
                        {
                            target.IsBlocking = false;
                            result.Immune.Add(target.Id);
                            result.Log.Add($"{target} 格挡成功，完全免伤并向 {atk.Actor} 弹反");

                            // 挡下来算正面，打过去被挡算负面
                            Mood(target, 1, 0);
                            Mood(atk.Actor, 0, 1);

                            result.Attacks.Add(new AttackEvent
                            {
                                AttackerId = atk.Actor.Id,
                                TargetId = target.Id,
                                From = atk.Origin,
                                To = hit.Value,
                                Damage = 0,
                                Tag = damageTag,
                                Blocked = true
                            });

                            if (TryParryFacing(atk, target, out var back))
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

                        dmg = dmg / 2;
                        target.IsBlocking = false;
                        result.Log.Add($"{target} 格挡生效，伤害减半到 {dmg}");
                    }
                    else
                    {
                        target.IsBlocking = false;
                        result.Log.Add($"{target} 的格挡没对上，格挡结束");
                    }
                }

                int absorbed = ApplyDamage(target, dmg, result);

                // 命中按事件记，不看实际扣血；护盾吸收、锁血、后续轮减半格挡都算命中
                if (!atk.SuppressHitMood)
                {
                    if (!attackerHitAwarded)
                    {
                        Mood(atk.Actor, 1, 0);
                        attackerHitAwarded = true;
                    }
                    Mood(target, 0, 1);
                }

                result.Attacks.Add(new AttackEvent
                {
                    AttackerId = atk.Actor.Id,
                    TargetId = target.Id,
                    From = atk.Origin,
                    To = hit.Value,
                    Damage = dmg,
                    Tag = damageTag,
                    Killed = !target.Alive,
                    ShieldAbsorbed = absorbed
                });
            }
        }

        // ---------------------------------------------------------------- 构建

        /// <summary>
        /// 预览一张牌按某个朝向打出去的覆盖格。跟真实结算走同一套算法，
        /// 表现层只管画，不自己算范围
        /// </summary>
        public static List<GridPos> PreviewCells(BattleState state, Combatant actor, CardDef card, Facing facing)
        {
            var cells = new List<GridPos>();
            if (state == null || actor == null || card == null) return cells;

            var profile = card.OwnAttack ?? actor.Def.BasicAttack;
            if (profile == null) return cells;

            if (IsProjectileKind(profile.Kind) && profile.Shape == ShapeKind.Forward)
                return BuildPath(state, actor.Pos, facing, profile.Distance);

            return AttackResolver.ResolveShape(actor.Pos, facing, profile, state.Map);
        }

        private static AttackInstance BuildAttack(BattleState state, PlannedAction action)
        {
            var actor = action.Actor;
            actor.IsBlocking = false; // 自己一旦行动，格挡结束

            var profile = action.Card.OwnAttack ?? actor.Def.BasicAttack;
            if (profile == null) return null;

            if (profile.RequiresFacing && action.Card.UsesFacing) actor.Facing = action.Facing;

            // 触发攻击从放置点发起，普通攻击从角色当前位置
            var origin = action.TargetCell.IsValid ? action.TargetCell : actor.Pos;

            bool isProjectile = IsProjectileKind(profile.Kind);
            List<GridPos> path = null;
            List<GridPos> cells;

            if (isProjectile && profile.Shape == ShapeKind.Forward)
            {
                // 飞行物逐格推进，撞人即停，撞障碍即消
                path = BuildPath(state, origin, actor.Facing, profile.Distance);
                cells = path;
            }
            else
            {
                cells = AttackResolver.ResolveShape(origin, actor.Facing, profile, state.Map);
            }

            var hits = new List<KeyValuePair<Combatant, GridPos>>();
            foreach (var cell in cells)
            {
                var t = state.At(cell);
                if (t == null || t.Id == actor.Id) continue;
                hits.Add(new KeyValuePair<Combatant, GridPos>(t, cell));
                if (profile.Hit == HitPolicy.First) break;
            }

            return new AttackInstance
            {
                Action = action,
                Actor = actor,
                Profile = profile,
                Cells = cells,
                Path = path,
                FacingDir = actor.Facing,
                IsProjectile = isProjectile,
                Origin = origin,
                Hits = hits,
                Damage = (action.LockedDamage >= 0 ? action.LockedDamage : actor.EffectiveAttack) + action.Card.DamageBonus,
                SuppressHitMood = action.Priority == ActionPriority.TriggeredAttack
                    || action.Card == CardLibrary.Counter
            };
        }

        /// <summary>沿朝向逐格推进，出界、撞障碍、撞人都停。发射点本身也算路径第一格</summary>
        private static List<GridPos> BuildPath(BattleState state, GridPos origin, Facing facing, int distance)
        {
            var path = new List<GridPos>();
            Directions.ToOffset(facing, out int dx, out int dy);

            path.Add(origin);

            for (int i = 1; i <= distance; i++)
            {
                var pos = origin.Offset(dx * i, dy * i);
                if (!state.Map.IsWalkable(pos)) break;
                path.Add(pos);
                if (state.At(pos) != null) break;
            }

            return path;
        }

        // ---------------------------------------------------------------- 其余档位

        private static void ResolveBlock(PlannedAction action, int actionRound, RoundResult result)
        {
            var c = action.Actor;

            // 格挡只能朝上下左右，斜着举盾不成立
            if (!Directions.IsOrthogonal(action.Facing))
            {
                result.Log.Add($"{c} 想斜着举盾（{action.Facing}），格挡只能朝上下左右");
                return;
            }

            c.IsBlocking = true;
            c.BlockFacing = action.Facing;
            c.BlockCastRound = actionRound;
            c.Facing = action.Facing;
            result.Log.Add($"{c} 举盾，朝向 {action.Facing}");
        }

        /// <summary>
        /// 移动档同档同时结算。
        /// 规则（2026-12-15 老大拍板）：
        /// - 对方这轮会离开的格子，可以走过去
        /// - 多人终点撞同一格：速度高的占，速度一样用稳定伪随机
        /// 不能按角色编号一个个走，不然先算的人会占住格子
        /// </summary>
        private static void ResolveMoves(BattleState state, List<PlannedAction> moves, int actionRound, RoundResult result)
        {
            if (moves == null || moves.Count == 0) return;

            var movers = new List<PlannedAction>();

            // 不产生位移的（稍息、增益技能、消耗牌）先各自处理
            foreach (var action in moves)
            {
                var c = action.Actor;

                // 稍息不算行动：不位移、不改朝向，也不结束格挡。
                // 它占一个行动轮，作用是把后面的牌往后推，用来错开对手的预判
                if (action.Card.Kind == CardKind.Rest)
                {
                    result.Log.Add($"{c} 稍息，本行动轮不产生位移");
                    continue;
                }

                c.IsBlocking = false; // 自己一旦行动，格挡结束

                // 增益类技能：不产生位移，只挂状态或标记
                if (action.Card.Kind == CardKind.Skill
                    && action.Card.OwnAttack == null
                    && action.Card.Placable == null)
                {
                    if (action.Card.SelfStatus != null) c.AddStatus(action.Card.SelfStatus);
                    if (action.Card.ChargesOnAttack) c.ChargeAttack = true;
                    c.Facing = action.Facing;
                    result.Log.Add($"{c} 使用{action.Card.Name}");
                    continue;
                }

                // 增益类消耗牌归在移动档，但不产生位移
                if (action.Card.Kind == CardKind.Consumable)
                {
                    result.Log.Add($"{c} 使用{action.Card.Name}，本行动轮不产生位移");
                    continue;
                }

                movers.Add(action);
            }

            if (movers.Count == 0) return;

            var refused = new HashSet<int>();
            var moving = new HashSet<int>();

            foreach (var action in movers)
            {
                var c = action.Actor;

                // 斜向要角色特性或这张牌明确声明，没声明就只转身不动
                if (!Directions.IsOrthogonal(action.Facing)
                    && !action.Card.AllowsDiagonalMove
                    && !c.Def.AllowsDiagonalMove)
                {
                    refused.Add(c.Id);
                    continue;
                }

                moving.Add(c.Id);
            }

            var dest = new Dictionary<int, GridPos>();
            var lost = new Dictionary<int, string>();

            for (int guard = 0; guard < 32; guard++)
            {
                // 本轮要离开的人，他们的起始格算空；不走的人继续挡路
                var blockers = new HashSet<GridPos>();
                foreach (var c in state.Combatants)
                    if (c.Alive && !moving.Contains(c.Id)) blockers.Add(c.Pos);

                dest.Clear();
                bool changed = false;

                foreach (var action in movers)
                {
                    var c = action.Actor;
                    if (!moving.Contains(c.Id)) continue;

                    var d = ComputeMoveDestination(state, action, blockers);
                    dest[c.Id] = d;

                    if (d == c.Pos)
                    {
                        // 被墙或不动的人挡住，这轮走不了，下一轮算障碍
                        moving.Remove(c.Id);
                        lost[c.Id] = "没有空间";
                        changed = true;
                    }
                }

                if (changed) continue;

                // 终点撞同一格：速度高的占
                var byCell = new Dictionary<GridPos, List<int>>();
                foreach (var kv in dest)
                {
                    if (!byCell.TryGetValue(kv.Value, out var list))
                    {
                        list = new List<int>();
                        byCell[kv.Value] = list;
                    }

                    list.Add(kv.Key);
                }

                bool dropped = false;
                foreach (var kv in byCell)
                {
                    if (kv.Value.Count < 2) continue;

                    var contenders = kv.Value;
                    contenders.Sort((x, y) => CompareMovePriority(state, actionRound, x, y));

                    for (int i = 1; i < contenders.Count; i++)
                    {
                        var loser = contenders[i];
                        moving.Remove(loser);
                        lost[loser] = $"终点 {kv.Key} 被更快的人抢了";
                        dropped = true;
                    }
                }

                if (dropped) continue;

                break;
            }

            // 统一落地
            foreach (var action in movers)
            {
                var c = action.Actor;

                if (refused.Contains(c.Id))
                {
                    c.Facing = action.Facing;
                    result.Log.Add($"{c} 转向 {action.Facing}，但斜向移动没被声明，原地不动");
                    continue;
                }

                c.Facing = action.Facing;

                if (moving.Contains(c.Id) && dest.TryGetValue(c.Id, out var d) && d != c.Pos)
                {
                    var from = c.Pos;
                    c.Pos = d;
                    result.Log.Add($"{c} 从 {from} 移动到 {d}");
                }
                else
                {
                    var why = lost.TryGetValue(c.Id, out var reason) ? reason : "没有空间";
                    result.Log.Add($"{c} 想往 {action.Facing} 移动，{why}");
                }
            }
        }

        /// <summary>终点撞车时比速度，高的占；速度相同用局面算的稳定伪随机</summary>
        private static int CompareMovePriority(BattleState state, int actionRound, int aId, int bId)
        {
            var a = state.Alive(aId);
            var b = state.Alive(bId);
            int sa = a != null ? a.EffectiveSpeed : 0;
            int sb = b != null ? b.EffectiveSpeed : 0;

            int cmp = sb.CompareTo(sa); // 速度高的排前面
            if (cmp != 0) return cmp;

            return TieBreak(state, actionRound, bId).CompareTo(TieBreak(state, actionRound, aId));
        }

        /// <summary>稳定伪随机：同一局同一轮同一批人结果固定，回放能复现</summary>
        private static int TieBreak(BattleState state, int actionRound, int id)
        {
            unchecked
            {
                int h = state.BigRound * 73856093;
                h ^= state.SmallRound * 19349663;
                h ^= actionRound * 83492791;
                h ^= id * 7919;
                h ^= h >> 13;
                h *= 1274126177;
                h ^= h >> 16;
                return h;
            }
        }

        private static GridPos ComputeMoveDestination(BattleState state, PlannedAction action, HashSet<GridPos> blockers)
        {
            var c = action.Actor;

            Directions.ToOffset(action.Facing, out int dx, out int dy);

            int steps = c.Def.MoveDistance > 0 ? c.Def.MoveDistance : 1;

            // 玩家点了具体落点：只走到那儿，不超上限
            if (action.TargetCell.IsValid)
            {
                int dist = c.Pos.ChebyshevDistance(action.TargetCell);
                var onLine = c.Pos.Offset(dx * dist, dy * dist);

                if (onLine == action.TargetCell && dist > 0 && dist < steps) steps = dist;
            }

            var pos = c.Pos;
            for (int i = 0; i < steps; i++)
            {
                var dst = pos.Offset(dx, dy);
                if (!state.Map.IsWalkable(dst)) break;
                if (blockers.Contains(dst)) break;

                pos = dst;
            }

            return pos;
        }

        /// <summary>冲锋：攻击后移动到本次攻击覆盖的、离自己最远的一格</summary>
        private static void TryCharge(BattleState state, AttackInstance atk, RoundResult result)
        {
            var actor = atk.Actor;
            if (atk.Cells == null || atk.Cells.Count == 0) return;

            GridPos farthest = actor.Pos;
            int bestD = -1;

            for (int i = 0; i < atk.Cells.Count; i++)
            {
                int d = actor.Pos.ChebyshevDistance(atk.Cells[i]);
                if (d > bestD)
                {
                    bestD = d;
                    farthest = atk.Cells[i];
                }
            }

            if (farthest == actor.Pos) return;
            if (!state.Map.IsWalkable(farthest)) return;
            if (state.At(farthest) != null) return;

            var from = actor.Pos;
            actor.Pos = farthest;
            result.Log.Add($"{actor} 冲锋到 {farthest}");
        }

        private static void ResolvePlace(BattleState state, PlannedAction action, int actionRound, RoundResult result)
        {
            var c = action.Actor;
            var def = action.Card.Placable;

            if (def == null)
            {
                result.Log.Add($"{c} 的{action.Card.Name}没有放置物定义");
                return;
            }

            var pos = action.TargetCell;
            if (!pos.IsValid)
            {
                Directions.ToOffset(action.Facing, out int dx, out int dy);
                pos = c.Pos.Offset(dx, dy);
            }

            if (!state.Map.InBounds(pos))
            {
                result.Log.Add($"{c} 想把{def.Name}放在 {pos}，出界");
                return;
            }

            if (c.Pos.ChebyshevDistance(pos) > def.PlaceRange)
            {
                result.Log.Add($"{c} 想把{def.Name}放在 {pos}，超出放置范围 {def.PlaceRange}");
                return;
            }

            // 每人上限，超了顶掉最旧的
            int owned = 0;
            int oldest = -1;
            for (int i = 0; i < state.Placables.Count; i++)
            {
                if (state.Placables[i].Owner.Id != c.Id) continue;
                owned++;
                if (oldest < 0) oldest = i;
            }
            if (owned >= state.MaxPlacablesPerOwner && oldest >= 0)
                state.Placables.RemoveAt(oldest);

            state.Placables.Add(new Placable
            {
                Def = def,
                Owner = c,
                Pos = pos,
                BaseDamage = c.Panel.Attack, // 放置时的快照，之后面板变化不影响
                Facing = action.Facing,
                TriggersLeft = def.MaxTriggers,
                RoundsLeft = def.LifetimeRounds,
                Armed = def.ImmediateTrigger,
                CastRound = actionRound
            });

            result.Log.Add($"{c} 在 {pos} 放下了{def.Name}");
        }

        /// <summary>这个攻击是否依赖朝向</summary>
        private static bool AttackUsesFacing(PlannedAction action)
        {
            if (action == null || action.Card == null || action.Actor == null) return false;

            var profile = action.Card.OwnAttack ?? action.Actor.Def.BasicAttack;
            return profile != null && profile.RequiresFacing && action.Card.UsesFacing;
        }

        /// <summary>朝向能不能用：正交都行，斜向要有角色特性或这张牌声明</summary>
        private static bool AttackFacingAllowed(PlannedAction action)
        {
            if (Directions.IsOrthogonal(action.Facing)) return true;
            if (action.Card != null && action.Card.AllowsDiagonalAttack) return true;
            return action.Actor != null && action.Actor.Def != null && action.Actor.Def.AllowsDiagonalAttack;
        }

        /// <summary>
        /// 情感结算入口。按事件记，不看扣血；具体加/扣由调用处决定。
        /// 升级换牌由 Combatant.GainEmotion 记账，这里只负责加减
        /// </summary>
        private static void Mood(Combatant who, int positive, int negative)
        {
            if (who == null || !who.Alive) return;
            who.GainEmotion(positive, negative);
        }

        private static int ApplyDamage(Combatant target, int dmg, RoundResult result)
        {
            if (dmg <= 0) return 0;

            int absorbedTotal = 0;

            // 假血先扛
            if (target.Shield > 0)
            {
                int absorbed = dmg < target.Shield ? dmg : target.Shield;
                target.Shield -= absorbed;
                dmg -= absorbed;
                absorbedTotal = absorbed;

                if (absorbed > 0)
                    result.Log.Add($"{target} 的护盾吸收 {absorbed} 点，剩余护盾 {target.Shield}");

                if (dmg <= 0) return absorbedTotal;
            }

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

            return absorbedTotal;
        }

        // ---------------------------------------------------------------- 工具

        /// <summary>
        /// 攻击源格没有「源→格」位移，单独给方向标签：
        /// 攻击者本人在源格时取攻击者朝向；不在时四向都算。
        /// </summary>
        private static DirTag TagsAt(AttackInstance atk, GridPos cell)
        {
            // 红格贴 Z 轴，没有平面方向标签，天然不参与格挡、拼刀、精准
            if (DamageTagAt(atk, cell) == DamageTag.Red) return DirTag.Over;

            if (cell != atk.Origin) return AttackResolver.TagsFromOrigin(atk.Origin, cell);

            if (atk.Actor != null && atk.Actor.Pos == atk.Origin)
                return Directions.ToTags(atk.Actor.Facing);

            return DirTag.Up | DirTag.Down | DirTag.Left | DirTag.Right;
        }

        private static DamageTag DamageTagAt(AttackInstance atk, GridPos cell)
            => AttackResolver.DamageTagAt(atk.Profile, atk.Origin, atk.FacingDir, cell);

        /// <summary>
        /// 攻击范围相交，且至少有一个相交黑格上双方方向标签存在互为反向的基方向。
        /// 灰格只参与闪避、红格贴 Z 轴，都不进拼刀/精准
        /// </summary>
        private static bool HasRelativeTags(AttackInstance a, AttackInstance b)
        {
            for (int i = 0; i < a.Cells.Count; i++)
            {
                var cell = a.Cells[i];
                if (!b.Cells.Contains(cell)) continue;

                // 拼刀和精准只看黑格；灰格只参与闪避（后面做），红格也不参与
                if (DamageTagAt(a, cell) != DamageTag.Black) continue;
                if (DamageTagAt(b, cell) != DamageTag.Black) continue;

                var ta = TagsAt(a, cell);
                var tb = TagsAt(b, cell);
                if ((Directions.OppositeUnion(ta) & tb) != 0) return true;
            }

            return false;
        }

        /// <summary>
        /// 弹反方向：正常按源格指向受击者；源格命中源格时没有位移，改用攻击者方向兜底。
        /// </summary>
        private static bool TryParryFacing(AttackInstance atk, Combatant target, out Facing facing)
        {
            int dx = atk.Origin.X - target.Pos.X;
            int dy = atk.Origin.Y - target.Pos.Y;

            if (dx == 0 && dy == 0 && atk.Actor != null)
            {
                dx = atk.Actor.Pos.X - target.Pos.X;
                dy = atk.Actor.Pos.Y - target.Pos.Y;
            }

            if (!Directions.TryFromOffset(dx, dy, out facing)) return false;
            if (!Directions.IsOrthogonal(facing))
                facing = Directions.SnapToOrthogonal(dx, dy, target.Facing);
            return true;
        }

        private static bool Contains(List<GridPos> cells, GridPos pos) => cells.Contains(pos);

        private static bool IsProjectileKind(AttackKind kind)
            => kind == AttackKind.SmallProjectile
            || kind == AttackKind.LargeProjectile
            || kind == AttackKind.Thrown;

        /// <summary>
        /// 飞行物空中相撞。只有大型飞行物参与：大型引爆，小型照飞。
        /// 同格直接撞，相邻且相向在中间撞。
        /// </summary>
        private static void ProjectileCollide(BattleState state, AttackInstance a, AttackInstance b, List<AttackInstance> explosions)
        {
            if (a.Path == null || b.Path == null) return;

            bool aLarge = a.Profile.Kind == AttackKind.LargeProjectile;
            bool bLarge = b.Profile.Kind == AttackKind.LargeProjectile;
            if (!aLarge && !bLarge) return; // 小对小不撞

            if (!TryCollide(a, b, out var hitCell)) return;

            // 撞上的双方都没了，大型额外引爆
            a.Nullified = true;
            b.Nullified = true;

            a.CancelReason = aLarge ? "撞上对方飞行物，引爆" : "与对方飞行物同归于尽";
            b.CancelReason = bLarge ? "撞上对方飞行物，引爆" : "与对方飞行物同归于尽";

            // 情感按碰撞双方体型决定：小撞爆大 → 小方美梦、大方噩梦；大对大 → 双方噩梦
            if (aLarge && bLarge)
            {
                Mood(a.Actor, 0, 1);
                Mood(b.Actor, 0, 1);
            }
            else if (aLarge)
            {
                Mood(a.Actor, 0, 1);
                Mood(b.Actor, 1, 0);
            }
            else if (bLarge)
            {
                Mood(b.Actor, 0, 1);
                Mood(a.Actor, 1, 0);
            }

            if (aLarge) explosions.Add(MakeExplosion(state, a, hitCell));
            if (bLarge) explosions.Add(MakeExplosion(state, b, hitCell));
        }

        private static bool TryCollide(AttackInstance a, AttackInstance b, out GridPos cell)
        {
            // 撞的是飞行中的两段，发射点（Path[0]）不算
            for (int i = 1; i < a.Path.Count; i++)
            {
                for (int j = 1; j < b.Path.Count; j++)
                {
                    if (a.Path[i] == b.Path[j])
                    {
                        cell = a.Path[i];
                        return true;
                    }
                }
            }

            // 相邻格且相向
            Directions.ToOffset(a.FacingDir, out int adx, out int ady);
            Directions.ToOffset(b.FacingDir, out int bdx, out int bdy);
            if (adx == -bdx && ady == -bdy)
            {
                for (int i = 1; i < a.Path.Count; i++)
                {
                    for (int j = 1; j < b.Path.Count; j++)
                    {
                        if (a.Path[i].ChebyshevDistance(b.Path[j]) == 1)
                        {
                            cell = a.Path[i];
                            return true;
                        }
                    }
                }
            }

            cell = GridPos.Invalid;
            return false;
        }

        /// <summary>以爆炸点为中心生成一个 3×3 范围攻击，爆炸点即攻击源</summary>
        private static AttackInstance MakeExplosion(BattleState state, AttackInstance source, GridPos center)
        {
            var profile = new AttackProfile
            {
                Kind = source.Profile.Kind,
                Nature = source.Profile.Nature,
                Shape = ShapeKind.Around,
                Distance = 1,
                Hit = HitPolicy.All,
                RequiresFacing = false,
                DefaultDamageTag = source.Profile.DefaultDamageTag
            };

            var cells = AttackResolver.ResolveShape(center, Facing.Up, profile, state.Map);
            var hits = new List<KeyValuePair<Combatant, GridPos>>();
            foreach (var c in cells)
            {
                var t = state.At(c);
                if (t != null) hits.Add(new KeyValuePair<Combatant, GridPos>(t, c));
            }

            return new AttackInstance
            {
                Actor = source.Actor,
                Profile = profile,
                Cells = cells,
                Hits = hits,
                Damage = source.Damage,
                Origin = center,
                IsExplosion = true,
                SuppressHitMood = source.SuppressHitMood
            };
        }
    }
}
