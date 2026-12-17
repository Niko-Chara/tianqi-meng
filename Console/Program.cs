using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Tianqi.Core.Ai;
using Tianqi.Core.Battle;
using Tianqi.Core.Cards;
using Tianqi.Core.Grid;

namespace Tianqi.ConsoleApp
{
    internal static class Program
    {
        private static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            string scene = args.Length > 0 ? args[0] : "duel";
            switch (scene)
            {
                case "clash":
                    RunClash();
                    break;
                case "precise":
                    RunPrecise();
                    break;
                case "collide":
                    RunCollide();
                    break;
                case "cross":
                    RunCross();
                    break;
                case "large":
                    RunLargeCollide();
                    break;
                case "blast":
                    RunBlast();
                    break;
                case "thrown":
                    RunThrown();
                    break;
                case "trap":
                    RunTrap();
                    break;
                case "skill":
                    RunSkill();
                    break;
                case "consume":
                    RunConsume();
                    break;
                case "play":
                    Interactive.Run();
                    break;
                case "buff":
                    RunBuff();
                    break;
                case "four":
                    RunFourWay();
                    break;
                case "replay":
                    RunReplay();
                    break;
                case "html":
                    RunHtmlReport();
                    break;
                case "terrain":
                    RunTerrain();
                    break;
                case "full":
                    RunFull();
                    break;
                case "fighters":
                    RunFighters();
                    break;
                case "shield":
                    RunShield();
                    break;
                case "undo":
                    RunUndo();
                    break;
                case "diagonal":
                    RunDiagonal();
                    break;
                case "rest":
                    RunRest();
                    break;
                case "movesync":
                    RunMoveSync();
                    break;
                case "ai":
                    RunAi();
                    break;
                case "emotion":
                    RunEmotion();
                    break;
                case "dream":
                    RunDream();
                    break;
                case "precise2":
                    RunPrecise2();
                    break;
                case "tagrel":
                    RunTagRelative();
                    break;
                case "damagetag":
                    RunDamageTag();
                    break;
                default:
                    RunDuel();
                    break;
            }
        }

        // ------------------------------------------------------------ 场景

        /// <summary>剑士对弓手，常规对局</summary>
        private static void RunDuel()
        {
            var state = NewState();

            var meleeDef = Define("swordsman", "剑士", 4, 3, AttackProfile.Melee());
            var archerDef = Define("archer", "弓手", 2, 4, AttackProfile.Line(3));

            var melee = Spawn(state, 1, meleeDef, 3, 4, Facing.Up);
            var archer = Spawn(state, 2, archerDef, 3, 1, Facing.Down);

            Banner(state);
            new BattleRunner(state, Console.WriteLine).RunBigRound(PlanDuel);

            Summary(state, melee, archer);
        }

        /// <summary>两个大范围近战互砍，验证拼刀</summary>
        private static void RunClash()
        {
            var state = NewState();

            var aDef = Define("a", "甲(攻10)", 4, 3, AttackProfile.AroundMe(1));
            var bDef = Define("b", "乙(攻12)", 6, 3, AttackProfile.AroundMe(1));

            var a = Spawn(state, 1, aDef, 3, 3, Facing.Up);
            var b = Spawn(state, 2, bDef, 3, 4, Facing.Up);

            Banner(state);
            new BattleRunner(state, Console.WriteLine).RunBigRound((c, sr) => PlanAttackOnly(c), 1);

            Summary(state, a, b);
        }

        /// <summary>近战迎击飞行物，验证精准攻击</summary>
        private static void RunPrecise()
        {
            var state = NewState();

            var meleeDef = Define("melee", "剑士(攻10)", 4, 3, AttackProfile.Melee());
            var archerDef = Define("archer", "弓手(攻8)", 2, 4, AttackProfile.Line(3));

            var melee = Spawn(state, 1, meleeDef, 3, 4, Facing.Up);
            var archer = Spawn(state, 2, archerDef, 3, 1, Facing.Down);

            Banner(state);
            new BattleRunner(state, Console.WriteLine).RunBigRound((c, sr) => PlanAttackOnly(c), 1);

            Summary(state, melee, archer);
        }

        /// <summary>两个射手对射，验证相向相撞</summary>
        private static void RunCollide()
        {
            var state = NewState();
            var aDef = Define("a", "射手甲(攻8)", 2, 4, AttackProfile.Line(4));
            var bDef = Define("b", "射手乙(攻8)", 2, 4, AttackProfile.Line(4));

            var a = Spawn(state, 1, aDef, 0, 3, Facing.Right);
            var b = Spawn(state, 2, bDef, 6, 3, Facing.Left);

            Banner(state);
            new BattleRunner(state, Console.WriteLine).RunBigRound((c, sr) => PlanBoth(c, Facing.Right, Facing.Left), 1);

            Summary(state, a, b);
        }

        /// <summary>路径垂直交叉，验证同格相撞</summary>
        private static void RunCross()
        {
            var state = NewState();
            var aDef = Define("a", "射手甲(攻8)", 2, 4, AttackProfile.Line(4));
            var bDef = Define("b", "射手乙(攻8)", 2, 4, AttackProfile.Line(4));

            var a = Spawn(state, 1, aDef, 0, 2, Facing.Right);
            var b = Spawn(state, 2, bDef, 2, 0, Facing.Down);

            Banner(state);
            new BattleRunner(state, Console.WriteLine).RunBigRound((c, sr) => PlanBoth(c, Facing.Right, Facing.Down), 1);

            Summary(state, a, b);
        }

        /// <summary>大型飞行物撞上小型飞行物，验证引爆</summary>
        private static void RunLargeCollide()
        {
            var state = NewState();
            var bigDef = Define("big", "炮手(攻12)", 6, 2, AttackProfile.LargeBall(4));
            var smallDef = Define("small", "弓手(攻8)", 2, 4, AttackProfile.Line(4));

            var big = Spawn(state, 1, bigDef, 0, 3, Facing.Right);
            var small = Spawn(state, 2, smallDef, 6, 3, Facing.Left);

            Banner(state);
            new BattleRunner(state, Console.WriteLine).RunBigRound((c, sr) => PlanBoth(c, Facing.Right, Facing.Left), 1);

            Summary(state, big, small);
        }

        /// <summary>大型飞行物飞到末端爆炸</summary>
        private static void RunBlast()
        {
            var state = NewState();
            var bigDef = Define("big", "炮手(攻12)", 6, 2, AttackProfile.LargeBall(4));
            var dummyDef = Define("dummy", "靶子", 1, 1, AttackProfile.Melee());

            var big = Spawn(state, 1, bigDef, 0, 3, Facing.Right);
            var dummy = Spawn(state, 2, dummyDef, 5, 3, Facing.Left);

            Banner(state);
            new BattleRunner(state, Console.WriteLine).RunBigRound((c, sr) =>
            {
                if (c.Id != 1) return new List<PlannedAction>();
                var list = new List<PlannedAction>();
                Add(list, c, CardLibrary.Attack, Facing.Right);
                return list;
            }, 1);

            Summary(state, big, dummy);
        }

        /// <summary>投掷物砸向正在格挡的人，验证格挡无效</summary>
        private static void RunThrown()
        {
            var state = NewState();
            var blockerDef = Define("blocker", "盾兵(格挡)", 2, 2, AttackProfile.Melee());
            var throwerDef = Define("thrower", "投手(攻9)", 3, 3, AttackProfile.Thrown(4));

            var blocker = Spawn(state, 1, blockerDef, 3, 4, Facing.Up);
            var thrower = Spawn(state, 2, throwerDef, 3, 1, Facing.Down);

            Banner(state);
            new BattleRunner(state, Console.WriteLine).RunBigRound((c, sr) =>
            {
                var list = new List<PlannedAction>();
                if (c.Id == 1)
                    Add(list, c, CardLibrary.Block, Facing.Up);
                else
                    Add(list, c, CardLibrary.Attack, Facing.Down);
                return list;
            }, 1);

            Summary(state, blocker, thrower);
        }

        /// <summary>放置暗器，等人踩进来触发</summary>
        private static void RunTrap()
        {
            var state = NewState();

            var trapDef = new PlacableDef
            {
                Id = "needle",
                Name = "暗器",
                PlaceRange = 1,
                TriggerRange = 1,
                ImmediateTrigger = false,
                MaxTriggers = 1,
                Attack = AttackProfile.AroundMe(1)
            };

            var trapCard = new CardDef
            {
                Id = "needle",
                Name = "暗器",
                Kind = CardKind.Place,
                SpeedCost = 1,
                SlotPatterns = new SlotMask[0],
                UsesFacing = true,
                Placable = trapDef
            };

            var trapperDef = Define("trapper", "布陷者(攻10)", 4, 3, AttackProfile.Melee());
            var walkerDef = Define("walker", "路人", 2, 2, AttackProfile.Melee());

            var trapper = Spawn(state, 1, trapperDef, 3, 4, Facing.Up);
            var walker = Spawn(state, 2, walkerDef, 3, 1, Facing.Down);

            Banner(state);
            new BattleRunner(state, Console.WriteLine).RunBigRound((c, sr) =>
            {
                var list = new List<PlannedAction>();
                if (c.Id == 1)
                {
                    list.Add(new PlannedAction
                    {
                        Actor = c,
                        Card = trapCard,
                        Facing = Facing.Up,
                        Priority = ActionPriority.Place
                    });
                }
                else
                {
                    Add(list, c, CardLibrary.Move, Facing.Down);
                }
                return list;
            }, 2);

            Summary(state, trapper, walker);
        }

        /// <summary>验证技能 CD 周期：2 回合 CD 的技能应该在第 1、4 小回合可用</summary>
        private static void RunSkill()
        {
            var state = NewState();

            var skill = new CardDef
            {
                Id = "pierce",
                Name = "穿刺",
                Kind = CardKind.Skill,
                SpeedCost = 2,
                SlotPatterns = new[] { SlotMask.S2, SlotMask.S4 },
                UsesFacing = true,
                Cooldown = 2,
                OwnAttack = new AttackProfile
                {
                    Kind = AttackKind.Melee,
                    Shape = ShapeKind.Forward,
                    Distance = 3,
                    Hit = HitPolicy.First
                }
            };

            var heroDef = Define("hero", "剑士(穿刺CD2)", 4, 3, AttackProfile.Melee());
            var hero = Spawn(state, 1, heroDef, 3, 5, Facing.Up);
            hero.Skills.Add(skill);

            var dummyDef = Define("dummy", "靶子", 1, 1, AttackProfile.Melee());
            var dummy = Spawn(state, 2, dummyDef, 3, 2, Facing.Down);

            Banner(state);
            new BattleRunner(state, Console.WriteLine).RunBigRound((c, sr) =>
            {
                var list = new List<PlannedAction>();
                if (c.Id != 1) return list;

                Console.WriteLine($"  [小回合 {sr}] 手牌: {string.Join(" ", c.Hand.Select(x => x.Name))}");

                if (c.Hand.Contains(skill)) Add(list, c, skill, Facing.Up);
                else Add(list, c, CardLibrary.Attack, Facing.Up);

                return list;
            }, 5);

            Summary(state, hero, dummy);
        }

        /// <summary>验证消耗牌的库存与补牌：总共 3 张，手上最多 2 张</summary>
        private static void RunConsume()
        {
            var state = NewState();

            var tonic = new CardDef
            {
                Id = "tonic",
                Name = "补剂",
                Kind = CardKind.Consumable,
                SpeedCost = 1,
                SlotPatterns = new SlotMask[0],
                UsesFacing = false
            };

            var heroDef = Define("hero", "战士", 4, 3, AttackProfile.Melee());
            var hero = Spawn(state, 1, heroDef, 3, 5, Facing.Up);
            hero.ConsumableCard = tonic;

            var dummyDef = Define("dummy", "靶子", 1, 1, AttackProfile.Melee());
            var dummy = Spawn(state, 2, dummyDef, 3, 1, Facing.Down);

            Banner(state);
            new BattleRunner(state, Console.WriteLine).RunBigRound((c, sr) =>
            {
                var list = new List<PlannedAction>();
                if (c.Id != 1) return list;

                int inHand = c.Hand.Count(x => x == tonic);
                Console.WriteLine($"  [小回合 {sr}] 手上补剂 {inHand} 张，本大回合余量 {c.ConsumableLeft}");

                if (inHand > 0)
                {
                    Add(list, c, tonic, Facing.Up);
                    // 第一小回合故意用两张
                    if (sr == 1 && c.Hand.Count(x => x == tonic) > 0) Add(list, c, tonic, Facing.Up);
                }
                return list;
            }, 5);

            Summary(state, hero, dummy);
        }

        /// <summary>验证状态修正：攻击伤害加成、受伤百分比</summary>
        private static void RunBuff()
        {
            var state = NewState();

            var rage = new StatusDef
            {
                Id = "rage",
                Name = "狂怒",
                Kind = StatusKind.Buff,
                Duration = 2,
                Mod = new StatMod { Attack = 5, DamageTakenPercent = 100 }
            };

            var frail = new StatusDef
            {
                Id = "frail",
                Name = "脆弱",
                Kind = StatusKind.Debuff,
                Duration = 2,
                Mod = new StatMod { DamageTakenPercent = 150 }
            };

            var aDef = Define("a", "狂战士(攻10)", 4, 3, AttackProfile.Melee());
            var bDef = Define("b", "脆皮", 1, 1, AttackProfile.Melee());

            var a = Spawn(state, 1, aDef, 3, 4, Facing.Up);
            var b = Spawn(state, 2, bDef, 3, 3, Facing.Down);

            a.AddStatus(rage);
            b.AddStatus(frail);

            Console.WriteLine($"甲带狂怒，攻击伤害 {a.Panel.Attack} -> {a.EffectiveAttack}");
            Console.WriteLine($"乙带脆弱，受伤系数 {b.DamageTakenPercent}%");

            Banner(state);
            new BattleRunner(state, Console.WriteLine).RunBigRound((c, sr) =>
            {
                var list = new List<PlannedAction>();
                if (c.Id != 1) return list;
                Add(list, c, CardLibrary.Attack, Facing.Up);
                return list;
            }, 1);

            Summary(state, a, b);
        }

        private static Combatant[] BuildFourWay(BattleState state)
        {
            var swordsman = Define("sw1", "剑士A", 4, 3, AttackProfile.Melee());
            var archer = Define("arc1", "弓手A", 2, 4, AttackProfile.Line(3));
            var brawler = Define("sw2", "剑士B", 4, 3, AttackProfile.Melee());
            var archer2 = Define("arc2", "弓手B", 2, 4, AttackProfile.Line(3));

            return new[]
            {
                Spawn(state, 1, swordsman, 1, 1, Facing.DownRight),
                Spawn(state, 2, archer, 5, 1, Facing.DownLeft),
                Spawn(state, 3, brawler, 1, 5, Facing.UpRight),
                Spawn(state, 4, archer2, 5, 5, Facing.UpLeft)
            };
        }

        /// <summary>四人混战压测：多方同时结算、攻击桶两两配对</summary>
        private static void RunFourWay()
        {
            var state = NewState();
            var units = BuildFourWay(state);

            Banner(state);

            var runner = new BattleRunner(state, Console.WriteLine);
            while (!state.IsOver && state.BigRound <= 4)
            {
                runner.RunBigRound((unit, sr) =>
                {
                    var target = NearestEnemy(state, unit);
                    return target == null ? new List<PlannedAction>() : SimpleAi.Plan(state, unit, target);
                });
            }

            Summary(state, units);
        }

        /// <summary>验证回放：同一份输入记录重跑，结果必须一致</summary>
        private static void RunReplay()
        {
            var state = NewState();
            var units = BuildFourWay(state);

            var runner = new BattleRunner(state, _ => { });
            while (!state.IsOver && state.BigRound <= 4)
            {
                runner.RunBigRound((unit, sr) =>
                {
                    var target = NearestEnemy(state, unit);
                    return target == null ? new List<PlannedAction>() : SimpleAi.Plan(state, unit, target);
                });
            }

            var original = units.Select(u => u.Hp).ToArray();
            Console.WriteLine($"原局：{string.Join("  ", units.Select(u => $"{u.Def.Name} {u.Hp}"))}");
            Console.WriteLine($"记录行动轮数 {runner.History.Count}");

            var replayState = NewState();
            var replayUnits = BuildFourWay(replayState);
            var replayLog = new List<string>();
            BattleReplayer.Replay(runner.History, replayState, replayLog.Add);

            Console.WriteLine($"重放：{string.Join("  ", replayUnits.Select(u => $"{u.Def.Name} {u.Hp}"))}");
            Console.WriteLine($"重放日志 {replayLog.Count} 行");

            bool same = true;
            for (int i = 0; i < original.Length; i++)
                if (original[i] != replayUnits[i].Hp) same = false;

            Console.WriteLine(same ? "一致" : "不一致，回放有非确定性");
        }

        /// <summary>跑一局并生成 HTML 报告，浏览器直接打开看</summary>
        private static void RunHtmlReport()
        {
            var state = NewState();
            var units = BuildFourWay(state);

            var log = new List<string>();
            var runner = new BattleRunner(state, log.Add);

            while (!state.IsOver && state.BigRound <= 3)
            {
                runner.RunBigRound((unit, sr) =>
                {
                    var target = NearestEnemy(state, unit);
                    return target == null ? new List<PlannedAction>() : SimpleAi.Plan(state, unit, target);
                });
            }

            var html = BuildHtml(state, units, log);
            var dir = @"E:\TianqiMeng\build";
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, "battle.html");
            File.WriteAllText(path, html, Encoding.UTF8);

            Console.WriteLine($"对局结束，报告已生成：{path}");
            Console.WriteLine("浏览器打开就能看");
        }

        private static string BuildHtml(BattleState state, Combatant[] units, List<string> log)
        {
            var sb = new StringBuilder();

            sb.AppendLine("<!DOCTYPE html><html lang='zh-CN'><head><meta charset='utf-8'>");
            sb.AppendLine("<title>天启：梦之乡 · 对局记录</title>");
            sb.AppendLine("<style>");
            sb.AppendLine("body{background:#15151b;color:#d8d8e0;font-family:system-ui,'Microsoft YaHei',sans-serif;padding:28px;max-width:900px;margin:0 auto}");
            sb.AppendLine("h1{font-size:22px;font-weight:600;margin-bottom:4px}");
            sb.AppendLine("h2{font-size:15px;font-weight:500;color:#9a9aab;margin-top:28px}");
            sb.AppendLine(".map{display:grid;grid-template-columns:repeat(7,52px);gap:3px;margin:18px 0}");
            sb.AppendLine(".cell{width:52px;height:52px;background:#22222b;border-radius:6px;display:flex;align-items:center;justify-content:center;font-size:12px;color:#b8b8c8}");
            sb.AppendLine(".u1{background:#33415c}.u2{background:#5c3341}.u3{background:#335c46}.u4{background:#5c5633}");
            sb.AppendLine(".dead{opacity:.35;text-decoration:line-through}");
            sb.AppendLine(".units{display:flex;gap:18px;flex-wrap:wrap;font-size:13px;margin-top:8px}");
            sb.AppendLine(".log{white-space:pre-wrap;font-family:Consolas,monospace;font-size:13px;line-height:1.7;background:#1c1c24;padding:16px;border-radius:8px;border:1px solid #2a2a35}");
            sb.AppendLine("</style></head><body>");
            sb.AppendLine("<h1>天启：梦之乡 · 对局记录</h1>");
            sb.AppendLine($"<div style='color:#7a7a8a;font-size:13px'>大回合 {state.BigRound} 结束时状态</div>");

            sb.AppendLine("<div class='map'>");
            for (int y = 0; y < state.Map.Height; y++)
            {
                for (int x = 0; x < state.Map.Width; x++)
                {
                    var p = new GridPos(x, y);
                    Combatant occ = null;
                    foreach (var u in units)
                        if (u.Pos == p) occ = u;

                    if (occ == null)
                        sb.AppendLine("<div class='cell'></div>");
                    else
                        sb.AppendLine($"<div class='cell u{occ.Id}{(occ.Alive ? "" : " dead")}'>{occ.Def.Name}</div>");
                }
            }
            sb.AppendLine("</div>");

            sb.AppendLine("<div class='units'>");
            foreach (var u in units)
                sb.AppendLine($"<div>{u.Def.Name} · HP {u.Hp}/{u.Panel.MaxHp} · 攻击伤害 {u.EffectiveAttack} · 位置 {u.Pos}</div>");
            sb.AppendLine("</div>");

            sb.AppendLine("<h2>逐轮日志</h2><div class='log'>");
            sb.AppendLine(System.Net.WebUtility.HtmlEncode(string.Join("\n", log)));
            sb.AppendLine("</div></body></html>");

            return sb.ToString();
        }

        /// <summary>地形障碍：挡移动、挡弹道</summary>
        private static void RunTerrain()
        {
            var state = NewState();
            state.Map.SetBlocked(new GridPos(3, 4), true);
            state.Map.SetBlocked(new GridPos(3, 3), true);

            var shooterDef = Define("shooter", "射手", 2, 4, AttackProfile.Line(4));
            var dummyDef = Define("dummy", "靶子", 1, 1, AttackProfile.Melee());

            var shooter = Spawn(state, 1, shooterDef, 3, 5, Facing.Up);
            var dummy = Spawn(state, 2, dummyDef, 3, 1, Facing.Down);

            Banner(state);
            Console.WriteLine("墙在 (3,4) 和 (3,3)");

            new BattleRunner(state, Console.WriteLine).RunBigRound((c, sr) =>
            {
                var list = new List<PlannedAction>();
                if (c.Id != 1) return list;
                Add(list, c, CardLibrary.Attack, Facing.Up);
                Add(list, c, CardLibrary.Move, Facing.Up);
                return list;
            }, 1);

            Summary(state, shooter, dummy);
        }

        /// <summary>完整角色：技能 + 装备 + 消耗牌一起上场</summary>
        private static void RunFull()
        {
            var state = NewState();

            var pierce = new CardDef
            {
                Id = "pierce",
                Name = "穿刺",
                Kind = CardKind.Skill,
                SpeedCost = 2,
                SlotPatterns = new[] { SlotMask.S2, SlotMask.S4 },
                UsesFacing = true,
                Cooldown = 2,
                OwnAttack = new AttackProfile
                {
                    Kind = AttackKind.Melee,
                    Shape = ShapeKind.Forward,
                    Distance = 3,
                    Hit = HitPolicy.First
                }
            };

            var tonic = new CardDef
            {
                Id = "tonic",
                Name = "补剂",
                Kind = CardKind.Consumable,
                SpeedCost = 1,
                SlotPatterns = new SlotMask[0],
                UsesFacing = false
            };

            var blade = new EquipmentDef
            {
                Id = "blade",
                Name = "利刃",
                Color = SlotColor.Black,
                Mod = new StatMod { Attack = 2, DamageTakenPercent = 100 }
            };

            var plate = new EquipmentDef
            {
                Id = "plate",
                Name = "铁甲",
                Color = SlotColor.Gray,
                Mod = new StatMod { Speed = -2, DamageTakenPercent = 100 }
            };

            var heroDef = Define("hero", "剑士", 4, 3, AttackProfile.Melee());
            var hero = Spawn(state, 1, heroDef, 3, 5, Facing.Up);
            hero.Skills.Add(pierce);
            hero.TryEquip(blade);
            hero.ConsumableCard = tonic;

            var foeDef = Define("foe", "弓手", 2, 4, AttackProfile.Line(3));
            var foe = Spawn(state, 2, foeDef, 3, 1, Facing.Down);
            foe.TryEquip(plate);

            Console.WriteLine($"剑士带利刃，攻击伤害 {hero.Panel.Attack} -> {hero.EffectiveAttack}");
            Console.WriteLine($"弓手带铁甲，速度 {foe.Panel.Speed} -> {foe.EffectiveSpeed}");

            Banner(state);
            new BattleRunner(state, Console.WriteLine).RunBigRound((c, sr) =>
            {
                var list = new List<PlannedAction>();
                if (c.Id == 2) return SimpleAi.Plan(state, c, hero);

                if (c.Hand.Contains(pierce)) Add(list, c, pierce, Facing.Up);
                else Add(list, c, CardLibrary.Move, Facing.Up);

                return list;
            }, 2);

            Summary(state, hero, foe);
        }

        /// <summary>战士对射手：验证两格移动、两格攻击、突进与重斩</summary>
        private static void RunFighters()
        {
            var state = NewState();

            var warriorDef = CharacterLibrary.Warrior();
            var archerDef = CharacterLibrary.Archer();

            var warrior = Spawn(state, 1, warriorDef, 3, 5, Facing.Up);
            warrior.Skills.Add(warriorDef.SkillPool[0]); // 重斩
            warrior.Skills.Add(warriorDef.SkillPool[2]); // 突进

            var archer = Spawn(state, 2, archerDef, 3, 3, Facing.Down);
            archer.Skills.Add(archerDef.SkillPool[0]); // 穿云箭

            Console.WriteLine($"战士 移动 {warriorDef.MoveDistance} 格，攻击范围 2 格");
            Console.WriteLine($"射手 移动 {archerDef.MoveDistance} 格，攻击范围 3 格");

            Banner(state);
            new BattleRunner(state, Console.WriteLine).RunBigRound((c, sr) =>
            {
                if (c.Id == 2) return SimpleAi.Plan(state, c, warrior);

                var list = new List<PlannedAction>();

                // 突进先挂上，本小回合攻击会冲到最远格
                var charge = c.Skills.Count > 1 ? c.Skills[1] : null;
                if (charge != null && c.Hand.Contains(charge)) Add(list, c, charge, c.Facing);

                // 有重斩就用重斩，敌人不在最远格时能验证冲锋
                var cleave = c.Skills.Count > 0 ? c.Skills[0] : null;
                if (cleave != null && c.Hand.Contains(cleave)) Add(list, c, cleave, Facing.Up);
                else Add(list, c, CardLibrary.Attack, Facing.Up);

                return list;
            }, 2);

            Summary(state, warrior, archer);
        }

        /// <summary>假血：护盾先扛，扛完才扣生命</summary>
        private static void RunShield()
        {
            var state = NewState();

            var attackerDef = Define("atk", "攻击者(攻10)", 4, 3, AttackProfile.Melee());
            var shieldedDef = Define("def", "盾兵", 2, 3, AttackProfile.Melee());

            var attacker = Spawn(state, 1, attackerDef, 3, 4, Facing.Up);
            var shielded = Spawn(state, 2, shieldedDef, 3, 3, Facing.Down);
            shielded.Shield = 6;

            Console.WriteLine($"盾兵带护盾 {shielded.Shield}，生命 {shielded.Hp}");

            Banner(state);
            new BattleRunner(state, Console.WriteLine).RunBigRound((c, sr) =>
            {
                var list = new List<PlannedAction>();
                if (c.Id != 1) return list;
                Add(list, c, CardLibrary.Attack, Facing.Up);
                Add(list, c, CardLibrary.Attack, Facing.Up);
                return list;
            }, 1);

            Console.WriteLine($"结束后护盾 {shielded.Shield}，生命 {shielded.Hp}");
        }

        /// <summary>撤销：还手牌、退速度、退槽位、清冷却</summary>
        private static void RunUndo()
        {
            var state = NewState();

            var warrior = new Combatant(1, CharacterLibrary.Warrior())
            {
                Pos = new GridPos(3, 4),
                Facing = Facing.Up
            };
            warrior.OnBigRoundStart();
            warrior.OnSmallRoundStart();

            var dummyDef = Define("dummy", "木桩", 2, 3, AttackProfile.Melee());
            Spawn(state, 2, dummyDef, 3, 1, Facing.Down);

            Console.WriteLine($"起手 速度 {warrior.SpeedLeft}/{warrior.EffectiveSpeed}  槽位 {warrior.UsedSlots}  手牌 {warrior.Hand.Count}");

            var plan = new List<PlannedAction>();

            Add(plan, warrior, CardLibrary.Attack, Facing.Up);
            Check("第一张攻击占 2 号槽", plan.Count == 1 && warrior.UsedSlots == SlotMask.S2);
            Check("攻击扣 1 速", warrior.SpeedLeft == warrior.EffectiveSpeed - 1);

            Add(plan, warrior, CardLibrary.Attack, Facing.Up);
            Check("第二张攻击占 4 号槽", plan.Count == 2 && warrior.UsedSlots == (SlotMask.S2 | SlotMask.S4));

            int handBeforeBlock = warrior.Hand.Count;
            Add(plan, warrior, CardLibrary.Block, Facing.Up);
            Check("槽位被攻击占满后格挡打不出", plan.Count == 2 && warrior.Hand.Count == handBeforeBlock);

            // 撤回第二张攻击
            int handBeforeUndo = warrior.Hand.Count;
            var last = plan[plan.Count - 1];
            plan.RemoveAt(plan.Count - 1);
            warrior.RefundCard(last.Card, last.TakenSlots);

            Check("撤销后 4 号槽空出来", warrior.UsedSlots == SlotMask.S2);
            Check("撤销后退回 1 速", warrior.SpeedLeft == warrior.EffectiveSpeed - 1);
            Check("撤销后手牌多回一张", warrior.Hand.Count == handBeforeUndo + 1);

            Add(plan, warrior, CardLibrary.Block, Facing.Up);
            Check("槽位松开后格挡改占 3+4", plan.Count == 2 && warrior.UsedSlots == (SlotMask.S2 | SlotMask.S3 | SlotMask.S4));

            Add(plan, warrior, CardLibrary.Move, Facing.Up);
            Check("移动不占槽", plan.Count == 3 && warrior.UsedSlots == (SlotMask.S2 | SlotMask.S3 | SlotMask.S4));

            // 技能冷却：撤销后应当回到手上，下个小回合还能出
            var skill = CharacterLibrary.WarriorSkills()[0];
            warrior.Skills.Add(skill);
            warrior.OnSmallRoundStart();

            var skillPlan = new List<PlannedAction>();
            Add(skillPlan, warrior, skill, Facing.Up);
            Check("技能能进手并打出", skillPlan.Count == 1);
            Check("技能打出后进冷却", warrior.Cooldowns.TryGetValue(skill.Id, out int cd) && cd > 0);

            var used = skillPlan[0];
            warrior.RefundCard(used.Card, used.TakenSlots);
            Check("撤销后冷却清零", !warrior.Cooldowns.TryGetValue(skill.Id, out int cd2) || cd2 == 0);

            warrior.OnSmallRoundStart();
            Check("下个小回合技能回到手上", warrior.Hand.Contains(skill));

            // 消耗牌：撤销要把库存还回去
            var potion = new CardDef
            {
                Id = "potion",
                Name = "药水",
                Kind = CardKind.Consumable,
                SpeedCost = 1
            };
            warrior.ConsumableCard = potion;
            warrior.OnBigRoundStart();
            warrior.OnSmallRoundStart();

            int stockBefore = warrior.ConsumableLeft;
            var potionPlan = new List<PlannedAction>();
            Add(potionPlan, warrior, potion, Facing.Up);
            Check("消耗牌打出扣库存", potionPlan.Count == 1 && warrior.ConsumableLeft == stockBefore - 1);

            var potionUsed = potionPlan[0];
            warrior.RefundCard(potionUsed.Card, potionUsed.TakenSlots);
            Check("撤销消耗牌还库存", warrior.ConsumableLeft == stockBefore);

            Console.WriteLine();
            Console.WriteLine(passes == checks ? "全部通过" : $"失败 {checks - passes} 项");
        }

        private static int checks;
        private static int passes;

        private static void Check(string label, bool ok)
        {
            checks++;
            if (ok) passes++;
            Console.WriteLine($"[{(ok ? "OK" : "FAIL")}] {label}");
        }

        /// <summary>斜向移动：默认不许，角色或牌声明了才许</summary>
        private static void RunDiagonal()
        {
            // 1 没声明：斜着走不动，但朝向改了
            var state = NewState();
            var plain = Spawn(state, 1, Define("plain", "普通兵", 2, 3, AttackProfile.Melee()), 3, 5, Facing.Up);
            var foe = Spawn(state, 2, Define("foe", "木桩", 2, 3, AttackProfile.Melee()), 1, 1, Facing.Down);

            var res = ResolveMoveOnly(state, plain, CardLibrary.Move, Facing.UpRight, plain.Pos);
            Check("斜向移动被拒，位置不动", plain.Pos == new GridPos(3, 5));
            Check("朝向还是转过去了", plain.Facing == Facing.UpRight);
            Check("日志里说明了原因", res.Log.Exists(l => l.Contains("斜向")));

            // 2 牌声明了斜向：能走
            var cardDiag = new CardDef
            {
                Id = "move_diag",
                Name = "斜步",
                Kind = CardKind.Move,
                SpeedCost = 1,
                AllowsDiagonalMove = true
            };
            var res2 = ResolveMoveOnly(state, plain, cardDiag, Facing.UpRight, plain.Pos.Offset(1, -1));
            Check("牌声明斜向就能走", plain.Pos == new GridPos(4, 4));

            // 3 角色特性声明了斜向：能走
            var oddDef = Define("odd", "斜行者", 2, 3, AttackProfile.Melee());
            oddDef.AllowsDiagonalMove = true;
            var odd = Spawn(state, 3, oddDef, 3, 5, Facing.Up);
            ResolveMoveOnly(state, odd, CardLibrary.Move, Facing.UpLeft, odd.Pos.Offset(-1, -1));
            Check("角色特性声明斜向也能走", odd.Pos == new GridPos(2, 4));

            // 4 正交方向不受影响
            var straight = Spawn(state, 4, Define("straight", "直行者", 2, 3, AttackProfile.Melee()), 3, 5, Facing.Up);
            ResolveMoveOnly(state, straight, CardLibrary.Move, Facing.Up, straight.Pos.Offset(0, -1));
            Check("上下左右照常走", straight.Pos == new GridPos(3, 4));

            // 5 AI 靠近时不能挑斜向
            var aiState = NewState();
            var me = Spawn(aiState, 1, CharacterLibrary.Warrior(), 5, 5, Facing.Up);
            var target = Spawn(aiState, 2, Define("t", "目标", 2, 3, AttackProfile.Melee()), 1, 1, Facing.Down);
            me.OnBigRoundStart();
            me.OnSmallRoundStart();

            var plan = SimpleAi.Plan(aiState, me, target);
            var moveAction = plan.FirstOrDefault(a => a.Card != null && a.Card.Kind == CardKind.Move);
            Check("AI 排出了移动", moveAction != null);
            Check("AI 的移动方向是正交", moveAction != null && Directions.IsOrthogonal(moveAction.Facing));

            // 6 格挡也不能斜着
            var blockState = NewState();
            var blocker = Spawn(blockState, 1, Define("blk", "盾兵", 2, 3, AttackProfile.Melee()), 3, 5, Facing.Up);
            var blockDiag = ResolveMoveOnly(blockState, blocker, CardLibrary.Block, Facing.UpRight, blocker.Pos);
            Check("斜着举盾不成立", !blocker.IsBlocking);
            Check("斜举盾有原因说明", blockDiag.Log.Exists(l => l.Contains("格挡只能朝上下左右")));

            var blockOk = ResolveMoveOnly(blockState, blocker, CardLibrary.Block, Facing.Up, blocker.Pos);
            Check("正方向能举盾", blocker.IsBlocking && blockOk.Log.Exists(l => l.Contains("举盾")));

            Console.WriteLine();
            Console.WriteLine($"AI 朝向 {moveAction?.Facing}，起点 (5,5) 目标 (1,1)");
            Console.WriteLine(passes == checks ? "全部通过" : $"失败 {checks - passes} 项");
        }

        private static RoundResult ResolveMoveOnly(BattleState state, Combatant c, CardDef card, Facing facing, GridPos target)
        {
            var action = new PlannedAction
            {
                Actor = c,
                Card = card,
                Facing = facing,
                TargetCell = target,
                Priority = CardPriority.Of(card)
            };

            return ActionRoundResolver.Resolve(state, new List<PlannedAction> { action }, 1);
        }

        /// <summary>稍息：不算行动、不断格挡，但占一个行动轮来拖时机</summary>
        private static void RunRest()
        {
            // 1. 稍息不该断格挡
            var state = NewState();
            var defender = Spawn(state, 1, Define("def", "盾兵", 2, 3, AttackProfile.Melee()), 3, 3, Facing.Down);
            var attacker = Spawn(state, 2, Define("atk", "剑士", 4, 3, AttackProfile.Melee()), 3, 2, Facing.Down);

            defender.OnBigRoundStart();
            attacker.OnBigRoundStart();
            defender.OnSmallRoundStart();
            attacker.OnSmallRoundStart();

            int startHp = defender.Hp;
            int full = attacker.EffectiveAttack;
            Console.WriteLine($"盾兵 HP {startHp}，对手攻击伤害 {full}");

            var p1 = new List<PlannedAction>();
            Add(p1, defender, CardLibrary.Block, Facing.Up);
            ActionRoundResolver.Resolve(state, p1, 1);
            Check("举盾后进入格挡", defender.IsBlocking);

            var p2 = new List<PlannedAction>();
            Add(p2, defender, CardLibrary.Rest, Facing.Up);
            Add(p2, attacker, CardLibrary.Attack, Facing.Down);
            var r2 = ActionRoundResolver.Resolve(state, p2, 2);

            Check("稍息不断格挡：伤害减半而不是全额", defender.Hp == startHp - full / 2);
            Check("日志里有稍息", r2.Log.Exists(l => l.Contains("稍息")));
            Check("格挡吃到这一击后才断", !defender.IsBlocking);

            // 2. 稍息占一个行动轮，后面那张牌整体后移
            var s2 = NewState();
            var fast = Spawn(s2, 1, Define("fast", "快手", 4, 3, AttackProfile.Melee()), 3, 2, Facing.Down);
            var slow = Spawn(s2, 2, Define("slow", "慢手", 4, 3, AttackProfile.Melee()), 3, 3, Facing.Up);

            fast.OnBigRoundStart();
            slow.OnBigRoundStart();
            fast.OnSmallRoundStart();
            slow.OnSmallRoundStart();

            var fastPlan = new List<PlannedAction>();
            Add(fastPlan, fast, CardLibrary.Attack, Facing.Down);

            var slowPlan = new List<PlannedAction>();
            Add(slowPlan, slow, CardLibrary.Rest, Facing.Down);
            Add(slowPlan, slow, CardLibrary.Attack, Facing.Up);

            int fastHp0 = fast.Hp;
            var qa = new Queue<PlannedAction>(fastPlan);
            var qb = new Queue<PlannedAction>(slowPlan);

            Check("慢手排了 2 张，快手排了 1 张", slowPlan.Count == 2 && fastPlan.Count == 1);

            int round = 1;
            while (qa.Count > 0 || qb.Count > 0)
            {
                var actions = new List<PlannedAction>();
                if (qa.Count > 0) actions.Add(qa.Dequeue());
                if (qb.Count > 0) actions.Add(qb.Dequeue());

                ActionRoundResolver.Resolve(s2, actions, round);

                if (round == 1)
                {
                    Check("第 1 轮：快手已经打中", slow.Hp < slow.Panel.MaxHp);
                    Check("第 1 轮：慢手还在稍息，没出手", fast.Hp == fastHp0);
                }

                round++;
            }

            Check("第 2 轮：慢手的攻击才落下来", fast.Hp < fastHp0);

            Console.WriteLine();
            Console.WriteLine(passes == checks ? "全部通过" : $"失败 {checks - passes} 项");
        }

        /// <summary>移动档同时结算：两个人同一轮移动，不能按顺序互相堵</summary>
        private static void RunMoveSync()
        {
            // 各走各的：都动
            var s1 = NewState();
            var a1 = Spawn(s1, 1, Define("a", "甲", 4, 3, AttackProfile.Melee()), 1, 1, Facing.Right);
            var b1 = Spawn(s1, 2, Define("b", "乙", 4, 3, AttackProfile.Melee()), 5, 5, Facing.Up);
            a1.OnBigRoundStart();
            b1.OnBigRoundStart();
            a1.OnSmallRoundStart();
            b1.OnSmallRoundStart();

            var p1 = new List<PlannedAction>();
            Add(p1, a1, CardLibrary.Move, Facing.Right);
            Add(p1, b1, CardLibrary.Move, Facing.Up);
            ActionRoundResolver.Resolve(s1, p1, 1);
            Check("各走各的：两个人都动了", a1.Pos == new GridPos(2, 1) && b1.Pos == new GridPos(5, 4));

            // 同时走进同一格：速度高的占
            var s2 = NewState();
            var a2 = Spawn(s2, 1, Define("a", "甲", 4, 4, AttackProfile.Melee()), 1, 3, Facing.Right); // 速度 18
            var b2 = Spawn(s2, 2, Define("b", "乙", 4, 3, AttackProfile.Melee()), 3, 3, Facing.Left);  // 速度 16
            a2.OnBigRoundStart();
            b2.OnBigRoundStart();
            a2.OnSmallRoundStart();
            b2.OnSmallRoundStart();

            var p2 = new List<PlannedAction>();
            Add(p2, a2, CardLibrary.Move, Facing.Right);
            Add(p2, b2, CardLibrary.Move, Facing.Left);
            ActionRoundResolver.Resolve(s2, p2, 1);
            Check("抢同一格：速度高的占下", a2.Pos == new GridPos(2, 3) && b2.Pos == new GridPos(3, 3));

            // 速度一样时用稳定伪随机：恰好一个人进去
            var s2b = NewState();
            var a2b = Spawn(s2b, 1, Define("a", "甲", 4, 3, AttackProfile.Melee()), 1, 3, Facing.Right);
            var b2b = Spawn(s2b, 2, Define("b", "乙", 4, 3, AttackProfile.Melee()), 3, 3, Facing.Left);
            a2b.OnBigRoundStart();
            b2b.OnBigRoundStart();
            a2b.OnSmallRoundStart();
            b2b.OnSmallRoundStart();

            var p2b = new List<PlannedAction>();
            Add(p2b, a2b, CardLibrary.Move, Facing.Right);
            Add(p2b, b2b, CardLibrary.Move, Facing.Left);
            ActionRoundResolver.Resolve(s2b, p2b, 1);
            bool aWon = a2b.Pos == new GridPos(2, 3);
            bool bWon = b2b.Pos == new GridPos(2, 3);
            Check("同速抢一格：恰好一个人进去", aWon != bWon);

            // 对方这轮要离开的格子可以走进去
            var s3 = NewState();
            var a3 = Spawn(s3, 1, Define("a", "甲", 4, 3, AttackProfile.Melee()), 2, 1, Facing.Right);
            var b3 = Spawn(s3, 2, Define("b", "乙", 4, 3, AttackProfile.Melee()), 3, 1, Facing.Right);
            a3.OnBigRoundStart();
            b3.OnBigRoundStart();
            a3.OnSmallRoundStart();
            b3.OnSmallRoundStart();

            var p3 = new List<PlannedAction>();
            Add(p3, a3, CardLibrary.Move, Facing.Right);   // 走进乙要离开的格子
            Add(p3, b3, CardLibrary.Move, Facing.Right);   // 乙往前走
            ActionRoundResolver.Resolve(s3, p3, 1);
            Check("对方离开的格子可以走进去", a3.Pos == new GridPos(3, 1));
            Check("乙自己照常前进", b3.Pos == new GridPos(4, 1));

            // 对方不走，那格子还是挡着
            var s4 = NewState();
            var a4 = Spawn(s4, 1, Define("a", "甲", 4, 3, AttackProfile.Melee()), 2, 1, Facing.Right);
            var b4 = Spawn(s4, 2, Define("b", "乙", 4, 3, AttackProfile.Melee()), 3, 1, Facing.Right);
            a4.OnBigRoundStart();
            b4.OnBigRoundStart();
            a4.OnSmallRoundStart();
            b4.OnSmallRoundStart();

            var p4 = new List<PlannedAction>();
            Add(p4, a4, CardLibrary.Move, Facing.Right);
            ActionRoundResolver.Resolve(s4, p4, 1);
            Check("对方不动就挡着", a4.Pos == new GridPos(2, 1));

            Console.WriteLine();
            Console.WriteLine(passes == checks ? "全部通过" : $"失败 {checks - passes} 项");
        }

        /// <summary>AI：被威胁会举盾挡住来向，偶尔稍息拖时机，够不着就靠近</summary>
        private static void RunAi()
        {
            var state = NewState();
            var ai = new Combatant(1, CharacterLibrary.Warrior()) { Pos = new GridPos(3, 4), Facing = Facing.Up };
            var foe = new Combatant(2, CharacterLibrary.Archer()) { Pos = new GridPos(3, 2), Facing = Facing.Down };
            state.Add(ai);
            state.Add(foe);

            bool sawBlock = false;
            bool sawRest = false;
            bool facingWrong = false;
            int blockCount = 0;
            int restCount = 0;

            for (int big = 1; big <= 2; big++)
            {
                state.BigRound = big;
                ai.OnBigRoundStart();
                foe.OnBigRoundStart();

                for (int sr = 1; sr <= 5; sr++)
                {
                    state.SmallRound = sr;
                    ai.OnSmallRoundStart();
                    foe.OnSmallRoundStart();

                    var plan = SimpleAi.Plan(state, ai, foe);
                    foreach (var a in plan)
                    {
                        if (a.Card == CardLibrary.Block)
                        {
                            blockCount++;
                            sawBlock = true;
                            if (a.Facing != Facing.Up) facingWrong = true;
                        }
                        else if (a.Card == CardLibrary.Rest)
                        {
                            restCount++;
                            sawRest = true;
                        }
                    }
                }
            }

            Check("被射程覆盖时会举盾", sawBlock);
            Check("举盾朝向朝的是敌人那一边", sawBlock && !facingWrong);
            Check("偶尔会先稍息", sawRest);

            // 够不着的时候：不举盾，朝敌人走
            var s2 = NewState();
            var ai2 = new Combatant(1, CharacterLibrary.Warrior()) { Pos = new GridPos(3, 6), Facing = Facing.Up };
            var foe2 = new Combatant(2, CharacterLibrary.Archer()) { Pos = new GridPos(3, 0), Facing = Facing.Down };
            s2.Add(ai2);
            s2.Add(foe2);
            s2.BigRound = 1;
            s2.SmallRound = 1;
            ai2.OnBigRoundStart();
            ai2.OnSmallRoundStart();

            var plan2 = SimpleAi.Plan(s2, ai2, foe2);
            Check("够不着时不举盾", plan2.All(a => a.Card != CardLibrary.Block));
            Check("够不着时会靠近", plan2.Any(a => a.Card != null && a.Card.Kind == CardKind.Move));

            Console.WriteLine();
            Console.WriteLine($"两轮共 10 个小回合：举盾 {blockCount} 次，稍息 {restCount} 次");
            Console.WriteLine(passes == checks ? "全部通过" : $"失败 {checks - passes} 项");
        }

        /// <summary>情感：涨分、升级、按正负比例抽专属牌、门槛过滤，以及结算里的加减</summary>
        private static void RunEmotion()
        {
            var pool = new[]
            {
                MoodCard("p1", "热血", EmotionTag.Positive, 0),
                MoodCard("p2", "执念", EmotionTag.Positive, 4),
                MoodCard("p3", "狂热", EmotionTag.Positive, 10),
                MoodCard("n1", "胆怯", EmotionTag.Negative, 0),
                MoodCard("n2", "怨毒", EmotionTag.Negative, 4),
                MoodCard("n3", "疯狂", EmotionTag.Negative, 10)
            };

            // 门槛：3 / 7 / 12 / 18 / 25
            var state = NewState();
            var def = Define("mood", "情绪兵", 4, 3, AttackProfile.Melee());
            def.EmotionPool = pool;
            var c = Spawn(state, 1, def, 3, 3, Facing.Up);

            Check("0 级起步", c.EmotionLevel == 0 && c.EmotionTotal == 0);
            Check("到 3 点升 1 级", c.GainEmotion(3, 0) == 1 && c.EmotionLevel == 1);
            Check("到 7 点升 2 级", c.GainEmotion(4, 0) == 1 && c.EmotionLevel == 2);
            Check("到 12 点升 3 级", c.GainEmotion(5, 0) == 1 && c.EmotionLevel == 3);
            Check("到 18 点升 4 级", c.GainEmotion(6, 0) == 1 && c.EmotionLevel == 4);
            Check("到 25 点升 5 级", c.GainEmotion(7, 0) == 1 && c.EmotionLevel == 5);
            Check("五级封顶", c.GainEmotion(30, 0) == 0 && c.EmotionLevel == 5);
            Check("升了 5 级就攒 5 张待领", c.PendingEmotionCards == 5);

            // 抽牌：正面够多就只出正面，门槛不够的不出现
            var s2 = NewState();
            var def2 = Define("mood2", "情绪兵二", 4, 3, AttackProfile.Melee()) ;
            def2.EmotionPool = pool;
            var d2 = Spawn(s2, 2, def2, 3, 3, Facing.Up);
            d2.GainEmotion(7, 0);

            var offer = EmotionDeck.BuildOffer(d2);
            Check("正面 7 点时只出正面牌", offer.All(x => x.Emotion == EmotionTag.Positive));
            Check("门槛 10 的牌还没解锁", offer.All(x => x.Id != "p3"));
            Check("够门槛的两张都出来了", offer.Count == 2);
            Check("门槛高的排前面", offer[0].Id == "p2");

            // 纯负面
            var s3 = NewState();
            var def3 = Define("mood3", "情绪兵三", 4, 3, AttackProfile.Melee());
            def3.EmotionPool = pool;
            var d3 = Spawn(s3, 3, def3, 3, 3, Facing.Up);
            d3.GainEmotion(0, 5);

            var offer3 = EmotionDeck.BuildOffer(d3);
            Check("负面 5 点时只出负面牌", offer3.Count > 0 && offer3.All(x => x.Emotion == EmotionTag.Negative));

            // 混合比例
            var s4 = NewState();
            var def4 = Define("mood4", "情绪兵四", 4, 3, AttackProfile.Melee());
            def4.EmotionPool = pool;
            var d4 = Spawn(s4, 4, def4, 3, 3, Facing.Up);
            d4.GainEmotion(7, 5);

            var offer4 = EmotionDeck.BuildOffer(d4);
            int posCount = offer4.Count(x => x.Emotion == EmotionTag.Positive);
            int negCount = offer4.Count(x => x.Emotion == EmotionTag.Negative);
            Check("正 7 负 5：三张里正面占两张", posCount == 2 && negCount == 1);

            // 门槛到了就解锁
            var s5 = NewState();
            var def5 = Define("mood5", "情绪兵五", 4, 3, AttackProfile.Melee());
            def5.EmotionPool = pool;
            var d5 = Spawn(s5, 5, def5, 3, 3, Facing.Up);
            d5.GainEmotion(10, 0);

            var offer5 = EmotionDeck.BuildOffer(d5);
            Check("正面 10 点后最高门槛的牌解锁", offer5.Exists(x => x.Id == "p3"));

            // 结算里真的会加减
            var s6 = NewState();
            var hitter = Spawn(s6, 1, Define("hit", "攻击方", 4, 3, AttackProfile.Melee()), 3, 3, Facing.Up);
            var victim = Spawn(s6, 2, Define("vic", "挨打方", 2, 3, AttackProfile.Melee()), 3, 2, Facing.Down);
            hitter.OnBigRoundStart();
            victim.OnBigRoundStart();
            hitter.OnSmallRoundStart();
            victim.OnSmallRoundStart();

            var p6 = new List<PlannedAction>();
            Add(p6, hitter, CardLibrary.Attack, Facing.Up);
            ActionRoundResolver.Resolve(s6, p6, 1);

            Check("打中人：攻击方涨正面", hitter.PositiveEmotion == 1);
            Check("被打中：挨打方涨负面", victim.NegativeEmotion == 1);

            // 落空
            var s7 = NewState();
            var misser = Spawn(s7, 1, Define("miss", "空挥者", 4, 3, AttackProfile.Melee()), 3, 3, Facing.Up);
            Spawn(s7, 2, Define("far", "远处的人", 2, 3, AttackProfile.Melee()), 1, 1, Facing.Down);
            misser.OnBigRoundStart();
            misser.OnSmallRoundStart();

            var p7 = new List<PlannedAction>();
            Add(p7, misser, CardLibrary.Attack, Facing.Right);
            ActionRoundResolver.Resolve(s7, p7, 1);
            Check("打空：不再加情感", misser.NegativeEmotion == 0 && misser.PositiveEmotion == 0);

            // 格挡成功
            var s8 = NewState();
            var guarder = Spawn(s8, 1, Define("guard", "格挡者", 2, 3, AttackProfile.Melee()), 3, 2, Facing.Up);
            var striker = Spawn(s8, 2, Define("strike", "进攻者", 4, 3, AttackProfile.Melee()), 3, 1, Facing.Down);
            guarder.OnBigRoundStart();
            striker.OnBigRoundStart();
            guarder.OnSmallRoundStart();
            striker.OnSmallRoundStart();

            var p8 = new List<PlannedAction>();
            Add(p8, guarder, CardLibrary.Block, Facing.Up);
            Add(p8, striker, CardLibrary.Attack, Facing.Down);
            var r8 = ActionRoundResolver.Resolve(s8, p8, 1);

            Check("格挡成功：挡的人涨正面", guarder.PositiveEmotion == 1);
            Check("被挡：攻击的人涨负面", striker.NegativeEmotion == 1);
            Check("格挡成功排出一张弹反", r8.ExtraActions.Count == 1 && r8.ExtraActions[0].Card == CardLibrary.Counter);

            int strikerHpBeforeCounter = striker.Hp;
            ActionRoundResolver.Resolve(s8, r8.ExtraActions, 2);
            Check("弹反后的反击能打中", striker.Hp < strikerHpBeforeCounter);
            Check("弹反整段只加一次：反击命中不再加情感",
                guarder.PositiveEmotion == 1 && striker.NegativeEmotion == 1
                && guarder.NegativeEmotion == 0 && striker.PositiveEmotion == 0);

            // 护盾吸收也算命中，不看实际掉血
            var sShield = NewState();
            var shieldHitter = Spawn(sShield, 1, Define("shield_hitter", "护盾攻击方", 4, 3, AttackProfile.Melee()), 3, 4, Facing.Up);
            var shieldTarget = Spawn(sShield, 2, Define("shield_target", "护盾靶子", 2, 3, AttackProfile.Melee()), 3, 3, Facing.Down);
            shieldTarget.Shield = 100;
            int shieldHp = shieldTarget.Hp;
            ActionRoundResolver.Resolve(sShield, new List<PlannedAction>
            {
                Act(shieldHitter, CardLibrary.Attack, Facing.Up)
            }, 1);
            Check("护盾吸收也算命中：攻方美梦+1", shieldHitter.PositiveEmotion == 1);
            Check("护盾吸收也算命中：目标噩梦+1", shieldTarget.NegativeEmotion == 1 && shieldTarget.Hp == shieldHp);

            // 范围攻击打中多人：攻方只+1美梦，每个目标各+1噩梦
            var sAoe = NewState();
            var aoe = Spawn(sAoe, 1, Define("aoe", "范围攻击者", 3, 3, AttackProfile.AroundMe(1)), 3, 3, Facing.Up);
            var aoeA = Spawn(sAoe, 2, Define("aoe_a", "范围目标甲", 1, 3, AttackProfile.Melee()), 3, 2, Facing.Down);
            var aoeB = Spawn(sAoe, 3, Define("aoe_b", "范围目标乙", 1, 3, AttackProfile.Melee()), 2, 3, Facing.Left);
            ActionRoundResolver.Resolve(sAoe, new List<PlannedAction>
            {
                Act(aoe, CardLibrary.Attack, Facing.Up)
            }, 1);
            Check("范围打中两个目标：攻方美梦只+1", aoe.PositiveEmotion == 1);
            Check("范围打中两个目标：每个目标各+1噩梦", aoeA.NegativeEmotion == 1 && aoeB.NegativeEmotion == 1);

            // 后续轮减半的格挡不算被格挡，按正常击中
            var sHalf = NewState();
            var halfStriker = Spawn(sHalf, 1, Define("half_striker", "半挡攻击方", 4, 3, AttackProfile.Melee()), 3, 1, Facing.Down);
            var halfGuard = Spawn(sHalf, 2, Define("half_guard", "半挡方", 2, 3, AttackProfile.Melee()), 3, 2, Facing.Up);
            halfGuard.IsBlocking = true;
            halfGuard.BlockFacing = Facing.Up;
            halfGuard.BlockCastRound = 0;
            int halfHp = halfGuard.Hp;
            var halfRes = ActionRoundResolver.Resolve(sHalf, new List<PlannedAction>
            {
                Act(halfStriker, CardLibrary.Attack, Facing.Down)
            }, 1);
            Check("后续轮减半格挡按正常命中：攻方美梦+1", halfStriker.PositiveEmotion == 1);
            Check("后续轮减半格挡按正常命中：守方噩梦+1", halfGuard.NegativeEmotion == 1);
            Check("后续轮减半格挡不算弹反", halfRes.ExtraActions.Count == 0
                && halfGuard.Hp == halfHp - halfStriker.EffectiveAttack / 2);

            // 同轮被弹反后本轮无敌：后续再打也不加情感
            var sImmune = NewState();
            var immuneTarget = Spawn(sImmune, 3, Define("immune_target", "无敌目标", 2, 3, AttackProfile.Melee()), 3, 3, Facing.Up);
            var immuneTop = Spawn(sImmune, 1, Define("immune_top", "上方攻击方", 4, 3, AttackProfile.Melee()), 3, 2, Facing.Down);
            var immuneSide = Spawn(sImmune, 2, Define("immune_side", "侧面射手", 4, 3, AttackProfile.Line(3)), 0, 3, Facing.Right);
            ActionRoundResolver.Resolve(sImmune, new List<PlannedAction>
            {
                Act(immuneTarget, CardLibrary.Block, Facing.Up, ActionPriority.Block),
                Act(immuneTop, CardLibrary.Attack, Facing.Down),
                Act(immuneSide, CardLibrary.Attack, Facing.Right)
            }, 1);
            Check("弹反后本轮无敌：后续攻击不加攻击方美梦",
                immuneSide.PositiveEmotion == 0 && immuneSide.NegativeEmotion == 0
                && immuneTop.NegativeEmotion == 1);
            Check("弹反目标不因后续无敌攻击再加噩梦",
                immuneTarget.PositiveEmotion == 1 && immuneTarget.NegativeEmotion == 0);

            // 拼刀胜方打中：成功+1、命中+1；败方失败+1、被击中+1
            var sClashHit = NewState();
            var clashWeak = Spawn(sClashHit, 1, Define("clash_weak", "拼刀弱方", 4, 3, AttackProfile.Melee()), 3, 3, Facing.Right);
            var clashStrong = Spawn(sClashHit, 2, Define("clash_strong", "拼刀强方", 6, 3, AttackProfile.Melee()), 4, 3, Facing.Left);
            ActionRoundResolver.Resolve(sClashHit, new List<PlannedAction>
            {
                Act(clashWeak, CardLibrary.Attack, Facing.Right),
                Act(clashStrong, CardLibrary.Attack, Facing.Left)
            }, 1);
            Check("拼刀胜方打中对手：美梦=成功+命中=2", clashStrong.PositiveEmotion == 2);
            Check("拼刀败方被击中：噩梦=失败+被击中=2", clashWeak.NegativeEmotion == 2);
            Check("拼刀胜负不串情感", clashStrong.NegativeEmotion == 0 && clashWeak.PositiveEmotion == 0);

            // 拼刀胜方没打中：只剩胜负各1
            var sClashNoHit = NewState();
            var clashFarWeak = Spawn(sClashNoHit, 1, Define("clash_far_weak", "拼刀远弱方", 4, 3,
                new AttackProfile { Kind = AttackKind.Melee, Shape = ShapeKind.Forward, Distance = 3, Hit = HitPolicy.First }), 3, 6, Facing.Up);
            var clashFarStrong = Spawn(sClashNoHit, 2, Define("clash_far_strong", "拼刀远强方", 6, 3,
                new AttackProfile { Kind = AttackKind.Melee, Shape = ShapeKind.Forward, Distance = 3, Hit = HitPolicy.First }), 3, 0, Facing.Down);
            ActionRoundResolver.Resolve(sClashNoHit, new List<PlannedAction>
            {
                Act(clashFarWeak, CardLibrary.Attack, Facing.Up),
                Act(clashFarStrong, CardLibrary.Attack, Facing.Down)
            }, 1);
            Check("拼刀没打中：胜方只拿成功美梦+1", clashFarStrong.PositiveEmotion == 1);
            Check("拼刀没打中：败方只拿失败噩梦+1", clashFarWeak.NegativeEmotion == 1);
            Check("拼刀没打中：双方没有额外情感",
                clashFarStrong.NegativeEmotion == 0 && clashFarWeak.PositiveEmotion == 0);

            // 拼刀平手：随机一方美梦+1、一方噩梦+1
            var sClashTie = NewState();
            var clashTieA = Spawn(sClashTie, 1, Define("clash_tie_a", "拼刀平手甲", 4, 3, AttackProfile.Melee()), 3, 3, Facing.Right);
            var clashTieB = Spawn(sClashTie, 2, Define("clash_tie_b", "拼刀平手乙", 4, 3, AttackProfile.Melee()), 4, 3, Facing.Left);
            ActionRoundResolver.Resolve(sClashTie, new List<PlannedAction>
            {
                Act(clashTieA, CardLibrary.Attack, Facing.Right),
                Act(clashTieB, CardLibrary.Attack, Facing.Left)
            }, 1);
            Check("拼刀平手随机分：一方美梦+1、另一方噩梦+1",
                (clashTieA.PositiveEmotion == 1 && clashTieA.NegativeEmotion == 0
                    && clashTieB.NegativeEmotion == 1 && clashTieB.PositiveEmotion == 0)
                || (clashTieB.PositiveEmotion == 1 && clashTieB.NegativeEmotion == 0
                    && clashTieA.NegativeEmotion == 1 && clashTieA.PositiveEmotion == 0));

            // 精准近战赢：整段只算一次，后续近战命中不再加点
            var sPreciseWin = NewState();
            var preciseWinMelee = Spawn(sPreciseWin, 1, Define("pw_melee", "精准近战", 4, 3, AttackProfile.Melee()), 3, 5, Facing.Up);
            var preciseWinArcher = Spawn(sPreciseWin, 2, Define("pw_archer", "精准射手", 2, 3, AttackProfile.Line(3)), 3, 4, Facing.Down);
            int pwArcherHp = preciseWinArcher.Hp;
            ActionRoundResolver.Resolve(sPreciseWin, new List<PlannedAction>
            {
                Act(preciseWinMelee, CardLibrary.Attack, Facing.Up),
                Act(preciseWinArcher, CardLibrary.Attack, Facing.Down)
            }, 1);
            Check("精准近战赢：近战美梦+1", preciseWinMelee.PositiveEmotion == 1);
            Check("精准近战赢：飞行物方噩梦+1", preciseWinArcher.NegativeEmotion == 1);
            Check("精准后续命中不再额外加点", preciseWinArcher.Hp < pwArcherHp
                && preciseWinMelee.PositiveEmotion == 1 && preciseWinArcher.NegativeEmotion == 1
                && preciseWinMelee.NegativeEmotion == 0 && preciseWinArcher.PositiveEmotion == 0);

            // 精准近战输：反过来，后续飞行物命中不再加点
            var sPreciseLose = NewState();
            var preciseLoseMelee = Spawn(sPreciseLose, 1, Define("pl_melee", "弱近战", 2, 3, AttackProfile.Melee()), 3, 5, Facing.Up);
            var preciseLoseArcher = Spawn(sPreciseLose, 2, Define("pl_archer", "强射手", 4, 3, AttackProfile.Line(3)), 3, 4, Facing.Down);
            int plMeleeHp = preciseLoseMelee.Hp;
            ActionRoundResolver.Resolve(sPreciseLose, new List<PlannedAction>
            {
                Act(preciseLoseMelee, CardLibrary.Attack, Facing.Up),
                Act(preciseLoseArcher, CardLibrary.Attack, Facing.Down)
            }, 1);
            Check("精准近战输：飞行物方美梦+1", preciseLoseArcher.PositiveEmotion == 1);
            Check("精准近战输：近战方噩梦+1", preciseLoseMelee.NegativeEmotion == 1);
            Check("精准失败后飞行物命中不额外加点", preciseLoseMelee.Hp < plMeleeHp
                && preciseLoseArcher.PositiveEmotion == 1 && preciseLoseMelee.NegativeEmotion == 1
                && preciseLoseArcher.NegativeEmotion == 0 && preciseLoseMelee.PositiveEmotion == 0);

            // 精准同伤：近战美梦+1、飞行物方噩梦+1，两边都无事
            var sPreciseTie = NewState();
            var preciseTieMelee = Spawn(sPreciseTie, 1, Define("pt_melee", "精准同伤近战", 3, 3, AttackProfile.Melee()), 3, 5, Facing.Up);
            var preciseTieArcher = Spawn(sPreciseTie, 2, Define("pt_archer", "精准同伤射手", 3, 3, AttackProfile.Line(3)), 3, 4, Facing.Down);
            ActionRoundResolver.Resolve(sPreciseTie, new List<PlannedAction>
            {
                Act(preciseTieMelee, CardLibrary.Attack, Facing.Up),
                Act(preciseTieArcher, CardLibrary.Attack, Facing.Down)
            }, 1);
            Check("精准同伤：近战美梦+1、飞行物方噩梦+1",
                preciseTieMelee.PositiveEmotion == 1 && preciseTieArcher.NegativeEmotion == 1);
            Check("精准同伤：两边攻击照旧无事",
                preciseTieMelee.Hp == preciseTieMelee.Panel.MaxHp
                && preciseTieArcher.Hp == preciseTieArcher.Panel.MaxHp);

            // 小飞行物撞爆大飞行物：小方美梦+1、大方噩梦+1
            var sSmallLarge = NewState();
            var slSmall = Spawn(sSmallLarge, 1, Define("sl_small", "小飞行物方", 2, 3, AttackProfile.Line(6)), 0, 6, Facing.Right);
            var slLarge = Spawn(sSmallLarge, 2, Define("sl_large", "大飞行物方", 2, 3, AttackProfile.LargeBall(6)), 6, 6, Facing.Left);
            ActionRoundResolver.Resolve(sSmallLarge, new List<PlannedAction>
            {
                Act(slSmall, CardLibrary.Attack, Facing.Right, ActionPriority.Attack, new GridPos(0, 1)),
                Act(slLarge, CardLibrary.Attack, Facing.Left, ActionPriority.Attack, new GridPos(6, 1))
            }, 1);
            Check("小飞行物撞爆大飞行物：小方美梦+1", slSmall.PositiveEmotion == 1);
            Check("小飞行物撞爆大飞行物：大方噩梦+1", slLarge.NegativeEmotion == 1);
            Check("小飞行物撞爆大飞行物：其余情感不串",
                slSmall.NegativeEmotion == 0 && slLarge.PositiveEmotion == 0);

            // 大飞行物对大飞行物：双方各噩梦+1
            var sLargeLarge = NewState();
            var llA = Spawn(sLargeLarge, 1, Define("ll_a", "大飞行物甲", 2, 3, AttackProfile.LargeBall(6)), 0, 6, Facing.Right);
            var llB = Spawn(sLargeLarge, 2, Define("ll_b", "大飞行物乙", 2, 3, AttackProfile.LargeBall(6)), 6, 6, Facing.Left);
            ActionRoundResolver.Resolve(sLargeLarge, new List<PlannedAction>
            {
                Act(llA, CardLibrary.Attack, Facing.Right, ActionPriority.Attack, new GridPos(0, 1)),
                Act(llB, CardLibrary.Attack, Facing.Left, ActionPriority.Attack, new GridPos(6, 1))
            }, 1);
            Check("大飞行物对大飞行物：双方各噩梦+1",
                llA.NegativeEmotion == 1 && llB.NegativeEmotion == 1);
            Check("大飞行物对大飞行物：双方都不加美梦",
                llA.PositiveEmotion == 0 && llB.PositiveEmotion == 0);

            // 爆炸炸到人：大型飞行物方美梦只+1，每个被炸到的目标各噩梦+1
            var sBlast = NewState();
            var blaster = Spawn(sBlast, 1, Define("blaster", "大型飞行物方", 6, 3, AttackProfile.LargeBall(4)), 1, 3, Facing.Right);
            var blastA = Spawn(sBlast, 2, Define("blast_a", "爆炸目标甲", 1, 3, AttackProfile.Melee()), 3, 3, Facing.Down);
            var blastB = Spawn(sBlast, 3, Define("blast_b", "爆炸目标乙", 1, 3, AttackProfile.Melee()), 3, 2, Facing.Down);
            int blastAHp = blastA.Hp;
            ActionRoundResolver.Resolve(sBlast, new List<PlannedAction>
            {
                Act(blaster, CardLibrary.Attack, Facing.Right)
            }, 1);
            Check("爆炸命中：大型飞行物方美梦只+1", blaster.PositiveEmotion == 1);
            Check("爆炸命中：每个被炸到的目标各噩梦+1",
                blastA.NegativeEmotion == 1 && blastB.NegativeEmotion == 1);
            Check("爆炸命中：目标确实被炸到", blastA.Hp < blastAHp);

            // 触发攻击先不加情感
            var sTrigger = NewState();
            var triggerShooter = Spawn(sTrigger, 1, Define("trigger_shooter", "触发攻击方", 4, 3, AttackProfile.Melee()), 3, 4, Facing.Up);
            var triggerTarget = Spawn(sTrigger, 2, Define("trigger_target", "触发目标", 2, 3, AttackProfile.Melee()), 3, 3, Facing.Down);
            int triggerHp = triggerTarget.Hp;
            ActionRoundResolver.Resolve(sTrigger, new List<PlannedAction>
            {
                Act(triggerShooter, CardLibrary.Attack, Facing.Up, ActionPriority.TriggeredAttack)
            }, 1);
            Check("触发攻击命中暂不加攻方美梦", triggerShooter.PositiveEmotion == 0);
            Check("触发攻击命中暂不加目标噩梦",
                triggerTarget.NegativeEmotion == 0 && triggerTarget.Hp < triggerHp);

            Console.WriteLine();
            Console.WriteLine(passes == checks ? "全部通过" : $"失败 {checks - passes} 项");
        }

        /// <summary>梦境牌：测试数据、基础牌保留位、一区/二区、选牌领牌、AI、撤销与一次性</summary>
        private static void RunDream()
        {
            var warrior = CharacterLibrary.Warrior();
            var archer = CharacterLibrary.Archer();

            Check("战士有 10 张测试梦境牌", warrior.EmotionPool.Length == 10);
            Check("射手有 10 张测试梦境牌", archer.EmotionPool.Length == 10);
            Check("测试梦境牌全部 2 速", warrior.EmotionPool.All(c => c.SpeedCost == 2)
                && archer.EmotionPool.All(c => c.SpeedCost == 2));
            Check("测试梦境牌全部占 3 号槽", warrior.EmotionPool.All(c => c.SlotPatterns.Length == 1 && c.SlotPatterns[0] == SlotMask.S3)
                && archer.EmotionPool.All(c => c.SlotPatterns.Length == 1 && c.SlotPatterns[0] == SlotMask.S3));
            Check("测试梦境牌攻击伤害 +1", warrior.EmotionPool.All(c => c.Kind == CardKind.Attack && c.DamageBonus == 1)
                && archer.EmotionPool.All(c => c.Kind == CardKind.Attack && c.DamageBonus == 1));
            Check("美梦和噩梦都有门槛", warrior.EmotionPool.All(c => c.IsDreamCard && c.MinEmotion > 0)
                && archer.EmotionPool.All(c => c.IsDreamCard && c.MinEmotion > 0));
            Check("两个角色池里美梦噩梦都有", warrior.EmotionPool.Any(c => c.Emotion == EmotionTag.Positive)
                && warrior.EmotionPool.Any(c => c.Emotion == EmotionTag.Negative)
                && archer.EmotionPool.Any(c => c.Emotion == EmotionTag.Positive)
                && archer.EmotionPool.Any(c => c.Emotion == EmotionTag.Negative));

            // 一区：基础牌在最左边五个位置，非基础牌只能用后面五个位置
            var s1 = NewState();
            var hero = Spawn(s1, 1, warrior, 3, 5, Facing.Up);
            hero.OnBigRoundStart();
            hero.OnSmallRoundStart();

            Check("开局一区 5 张全是基础牌", hero.Hand.Count == 5 && hero.Hand.All(c => c.IsBasic));
            Check("基础牌顺序是攻攻挡息移", hero.Hand[0] == CardLibrary.Attack && hero.Hand[1] == CardLibrary.Attack
                && hero.Hand[2] == CardLibrary.Block && hero.Hand[3] == CardLibrary.Rest && hero.Hand[4] == CardLibrary.Move);
            Check("基础牌保留 5 位、非基础位 5 位", hero.ReservedBasicSlots == 5 && hero.NonBasicSlots == 5);

            var fillers = new CardDef[6];
            for (int i = 0; i < fillers.Length; i++)
            {
                fillers[i] = new CardDef
                {
                    Id = "dream_fill_" + i,
                    Name = "填充" + i,
                    Kind = CardKind.Attack,
                    SpeedCost = 1
                };
            }

            for (int i = 0; i < 5; i++) hero.AddToHandOrSecond(fillers[i]);
            Check("非基础位塞满后一区 10 张", hero.Hand.Count == 10 && hero.NonBasicInHandCount == 5 && hero.SecondZone.Count == 0);

            hero.AddToHandOrSecond(fillers[5]);
            Check("一区满了新牌进二区", hero.SecondZone.Count == 1 && hero.SecondZone.Contains(fillers[5]));

            hero.TakeFromHand(CardLibrary.Block);
            Check("打掉一张基础牌后一区 9 张", hero.Hand.Count == 9 && hero.CountBasicInHand() == 4);

            var extraDream = warrior.EmotionPool[0];
            hero.AddToHandOrSecond(extraDream);
            Check("基础位空着也不让梦境牌占", hero.SecondZone.Contains(extraDream) && hero.Hand.Count == 9);

            hero.OnSmallRoundStart();
            Check("新小回合基础牌补回最左边", hero.Hand.Count == 10
                && hero.CountBasicInHand() == 5
                && hero.Hand.Take(5).All(c => c.IsBasic));
            Check("基础牌保留位守住了，二区牌不抢", hero.NonBasicInHandCount == 5
                && hero.SecondZone.Contains(fillers[5]) && hero.SecondZone.Contains(extraDream));

            // 打不出去的牌退回手牌时，基础牌也必须重新排在左边
            var sOrder = NewState();
            var orderHero = Spawn(sOrder, 1, warrior, 3, 5, Facing.Up);
            orderHero.OnBigRoundStart();
            orderHero.OnSmallRoundStart();
            var orderDream = warrior.EmotionPool[0];
            orderHero.AddToHandOrSecond(orderDream);
            var orderPlan = new List<PlannedAction>();
            Add(orderPlan, orderHero, CardLibrary.Attack, Facing.Up);
            Add(orderPlan, orderHero, CardLibrary.Attack, Facing.Up);
            int beforeFail = orderHero.Hand.Count;
            Add(orderPlan, orderHero, CardLibrary.Block, Facing.Up);
            Check("格挡打不出后基础牌仍排最左边", orderHero.Hand.Count == beforeFail
                && orderHero.CountBasicInHand() == 3
                && orderHero.Hand.Take(3).All(c => c.IsBasic)
                && orderHero.Hand.Last() == orderDream);

            // 选牌：一级时给满三张，领走一张会进一区；候选外不能领
            var s2 = NewState();
            var hero2 = Spawn(s2, 1, warrior, 3, 5, Facing.Up);
            hero2.OnBigRoundStart();
            hero2.OnSmallRoundStart();
            hero2.GainEmotion(3, 0);

            var offer = EmotionDeck.BuildOffer(hero2);
            Check("第一次升级凑满三张美梦候选", offer.Count == 3 && offer.All(c => c.Emotion == EmotionTag.Positive));
            Check("门槛 7 的美梦还没解锁", offer.All(c => c.MinEmotion < 7));

            var chosen = offer[0];
            bool claimed = EmotionDeck.TryClaim(hero2, offer, chosen);
            Check("领牌从候选里挑，待选减一", claimed && hero2.PendingEmotionCards == 0
                && hero2.Hand.Contains(chosen) && chosen.IsDreamCard);
            Check("一区没满时领的牌直接进一区", hero2.Hand.Contains(chosen) && !hero2.SecondZone.Contains(chosen));

            hero2.GainEmotion(4, 0);
            var offer2 = EmotionDeck.BuildOffer(hero2);
            Check("7 点解锁门槛 7 的美梦", offer2.Count == 3 && offer2[0].MinEmotion == 7);

            var notInOffer = warrior.EmotionPool.First(c => c.Emotion == EmotionTag.Negative);
            Check("候选外的牌不能领", !EmotionDeck.TryClaim(hero2, offer2, notInOffer)
                && hero2.PendingEmotionCards == 1);

            // 只涨负面：只出噩梦牌，门槛同样生效
            var s3 = NewState();
            var hero3 = Spawn(s3, 1, warrior, 3, 5, Facing.Up);
            hero3.OnBigRoundStart();
            hero3.OnSmallRoundStart();
            hero3.GainEmotion(0, 7);

            var offer3 = EmotionDeck.BuildOffer(hero3);
            Check("只涨负面时只出噩梦牌", offer3.Count == 3 && offer3.All(c => c.Emotion == EmotionTag.Negative));
            Check("7 点解锁门槛 7 的噩梦", offer3[0].MinEmotion == 7);

            var s4 = NewState();
            var hero4 = Spawn(s4, 1, warrior, 3, 5, Facing.Up);
            hero4.OnBigRoundStart();
            hero4.OnSmallRoundStart();
            hero4.GainEmotion(12, 0);
            var offer4 = EmotionDeck.BuildOffer(hero4);
            Check("12 点解锁门槛 12 的美梦", offer4[0].MinEmotion == 12);

            // 一区满的时候，选到的牌进二区；基础位空着也不算空位
            var s5 = NewState();
            var hero5 = Spawn(s5, 1, warrior, 3, 5, Facing.Up);
            hero5.OnBigRoundStart();
            hero5.OnSmallRoundStart();
            for (int i = 0; i < 5; i++) hero5.AddToHandOrSecond(fillers[i]);
            hero5.GainEmotion(3, 0);

            var offer5 = EmotionDeck.BuildOffer(hero5);
            var pick5 = offer5[0];
            Check("一区满时领牌进二区", EmotionDeck.TryClaim(hero5, offer5, pick5)
                && hero5.SecondZone.Contains(pick5) && !hero5.Hand.Contains(pick5));

            hero5.TakeFromHand(CardLibrary.Block);
            hero5.GainEmotion(4, 0);
            var offer6 = EmotionDeck.BuildOffer(hero5);
            var pick6 = offer6[0];
            Check("基础位空着时领的梦境牌也进二区", EmotionDeck.TryClaim(hero5, offer6, pick6)
                && hero5.SecondZone.Contains(pick6) && hero5.Hand.Count == 9);

            // 二区不只放梦境牌：普通牌、技能牌也会溢出；一区腾出非基础位后从二区补
            var s6 = NewState();
            var hero6 = Spawn(s6, 1, warrior, 3, 5, Facing.Up);
            var skill6 = new CardDef
            {
                Id = "dream_test_skill",
                Name = "测试技能",
                Kind = CardKind.Skill,
                SpeedCost = 1,
                UsesFacing = false
            };
            hero6.Skills.Add(skill6);
            hero6.OnBigRoundStart();
            hero6.OnSmallRoundStart();

            var dreamMain = warrior.EmotionPool[2];
            var dreamSecond = warrior.EmotionPool[3];
            hero6.AddToHandOrSecond(dreamMain);
            for (int i = 0; i < 5; i++) hero6.AddToHandOrSecond(fillers[i]);
            hero6.AddToHandOrSecond(dreamSecond);

            Check("普通牌也会溢出进二区", hero6.Hand.Count == 10 && hero6.SecondZone.Count == 3
                && hero6.SecondZone.Contains(fillers[3]) && hero6.SecondZone.Contains(fillers[4]));
            Check("梦境牌满了也进二区", hero6.SecondZone.Contains(dreamSecond));

            hero6.TakeFromHand(dreamMain);
            hero6.OnSmallRoundStart();
            Check("下个小回合从二区补进一区空位", hero6.Hand.Count == 10
                && hero6.Hand.Contains(fillers[3]) && !hero6.SecondZone.Contains(fillers[3]));
            Check("二区按顺序补，后面的仍留在二区", hero6.SecondZone.Contains(fillers[4])
                && hero6.SecondZone.Contains(dreamSecond));

            var lateSkill = new CardDef
            {
                Id = "dream_late_skill",
                Name = "后补技能",
                Kind = CardKind.Skill,
                SpeedCost = 1,
                UsesFacing = false
            };
            hero6.Skills.Add(lateSkill);
            hero6.OnSmallRoundStart();
            Check("技能返回时一区满了也按同一规则进二区", hero6.SecondZone.Contains(lateSkill));

            // 梦境牌：排入后可从计划里撤销回来；用了的那张下个小回合不再回来
            var s7 = NewState();
            var hero7 = Spawn(s7, 1, warrior, 3, 5, Facing.Up);
            hero7.OnBigRoundStart();
            hero7.OnSmallRoundStart();

            var dreamA = warrior.EmotionPool[0];
            hero7.AddToHandOrSecond(dreamA);
            var planA = new List<PlannedAction>();
            bool plannedA = SimpleAi.AddCard(planA, hero7, dreamA, Facing.Up);
            Check("梦境牌能排进规划", plannedA && planA.Count == 1 && planA[0].Card == dreamA
                && planA[0].TakenSlots == SlotMask.S3);
            Check("排入后不在手牌，但计划里还拿着", !hero7.Hand.Contains(dreamA) && planA[0].Card == dreamA);

            hero7.RefundCard(planA[0].Card, planA[0].TakenSlots);
            Check("撤销梦境牌回手、槽位退回", hero7.Hand.Contains(dreamA)
                && hero7.UsedSlots == SlotMask.None && hero7.SpeedLeft == hero7.EffectiveSpeed);

            var planB = new List<PlannedAction>();
            bool plannedB = SimpleAi.AddCard(planB, hero7, dreamA, Facing.Up);
            hero7.OnSmallRoundStart();
            Check("用掉的梦境牌下个小回合不回来", plannedB
                && !hero7.Hand.Contains(dreamA) && !hero7.SecondZone.Contains(dreamA));

            var dreamB = warrior.EmotionPool[1];
            hero7.AddToHandOrSecond(dreamB);
            hero7.OnSmallRoundStart();
            Check("没用掉的梦境牌跨小回合保留", hero7.Hand.Contains(dreamB));

            // 二区不是只能看：里面的牌也能直接排进出牌，撤销退二区
            var sZone = NewState();
            var zoneHero = Spawn(sZone, 1, warrior, 3, 5, Facing.Up);
            zoneHero.OnBigRoundStart();
            zoneHero.OnSmallRoundStart();

            var zoneDream = warrior.EmotionPool[4];
            for (int i = 0; i < 5; i++) zoneHero.AddToHandOrSecond(fillers[i]);
            zoneHero.AddToHandOrSecond(zoneDream);
            int zoneHandCount = zoneHero.Hand.Count;

            var zonePlan = new List<PlannedAction>();
            bool zonePlanned = SimpleAi.AddCard(zonePlan, zoneHero, zoneDream, Facing.Up, null, true);
            Check("二区牌能直接排进规划", zonePlanned && zonePlan.Count == 1 && zonePlan[0].Card == zoneDream
                && zonePlan[0].FromSecondZone && zonePlan[0].TakenSlots == SlotMask.S3);
            Check("从二区打出后不进一区", !zoneHero.SecondZone.Contains(zoneDream)
                && zoneHero.Hand.Count == zoneHandCount);

            zoneHero.RefundCard(zonePlan[0].Card, zonePlan[0].TakenSlots, true);
            Check("撤销二区牌退回二区", zoneHero.SecondZone.Contains(zoneDream) && !zoneHero.Hand.Contains(zoneDream)
                && zoneHero.UsedSlots == SlotMask.None && zoneHero.SpeedLeft == zoneHero.EffectiveSpeed);

            // 同一张牌一区二区各有一张时，来源区要记准
            var sDup = NewState();
            var dupHero = Spawn(sDup, 1, warrior, 3, 5, Facing.Up);
            dupHero.OnBigRoundStart();
            dupHero.OnSmallRoundStart();
            var dupDream = warrior.EmotionPool[0];
            dupHero.AddToHandOrSecond(dupDream);
            for (int i = 0; i < 4; i++) dupHero.AddToHandOrSecond(fillers[i]);
            dupHero.AddToHandOrSecond(dupDream);
            Check("同名梦境牌可以一区二区各一张", dupHero.Hand.Contains(dupDream) && dupHero.SecondZone.Contains(dupDream));

            var dupPlan = new List<PlannedAction>();
            bool dupPlanned = SimpleAi.AddCard(dupPlan, dupHero, dupDream, Facing.Up, null, true);
            Check("指定二区来源时只拿二区那张", dupPlanned && dupHero.SecondZone.Count == 0
                && dupHero.Hand.Contains(dupDream));
            dupHero.RefundCard(dupPlan[0].Card, dupPlan[0].TakenSlots, true);
            Check("撤销只退回二区，不动一区那张", dupHero.SecondZone.Contains(dupDream)
                && dupHero.Hand.Contains(dupDream));

            // AI 会从二区拿牌：用非攻击牌把一区非基础位塞满，梦境牌只留在二区
            var sAiZone = NewState();
            var aiZone = Spawn(sAiZone, 1, CharacterLibrary.Warrior(), 3, 4, Facing.Up);
            var foeZone = Spawn(sAiZone, 2, Define("dream_zone_foe", "靶子", 1, 3, AttackProfile.Melee()), 3, 2, Facing.Down);
            aiZone.OnBigRoundStart();
            foeZone.OnBigRoundStart();
            aiZone.OnSmallRoundStart();
            foeZone.OnSmallRoundStart();

            for (int i = 0; i < 5; i++)
            {
                aiZone.AddToHandOrSecond(new CardDef
                {
                    Id = "dream_zone_fill_" + i,
                    Name = "占位挡牌" + i,
                    Kind = CardKind.Block,
                    SpeedCost = 1
                });
            }

            var aiZoneDream = aiZone.Def.EmotionPool[0];
            aiZone.AddToHandOrSecond(aiZoneDream);
            var aiZonePlan = SimpleAi.Plan(sAiZone, aiZone, foeZone);
            Check("AI 会从二区拿梦境牌", aiZonePlan.Any(a => a.Card == aiZoneDream && a.FromSecondZone));

            // 战斗结算：梦境牌攻击伤害确实 +1
            var s8 = NewState();
            var hunter = Spawn(s8, 1, warrior, 3, 4, Facing.Up);
            var target = Spawn(s8, 2, Define("dream_target", "靶子", 1, 3, AttackProfile.Melee()), 3, 3, Facing.Down);
            hunter.OnBigRoundStart();
            target.OnBigRoundStart();
            hunter.OnSmallRoundStart();
            target.OnSmallRoundStart();

            var damageDream = hunter.Def.EmotionPool[0];
            hunter.AddToHandOrSecond(damageDream);
            var damagePlan = new List<PlannedAction>();
            bool plannedDamage = SimpleAi.AddCard(damagePlan, hunter, damageDream, Facing.Up);
            int baseDamage = hunter.EffectiveAttack;
            int targetHp = target.Hp;
            ActionRoundResolver.Resolve(s8, damagePlan, 1);
            Check("梦境牌攻击伤害 +1", plannedDamage && target.Hp == targetHp - (baseDamage + 1));

            // AI：同样走自动领牌和用牌接口
            var s9 = NewState();
            var ai = Spawn(s9, 1, CharacterLibrary.Warrior(), 3, 4, Facing.Up);
            var foe = Spawn(s9, 2, Define("dream_foe", "靶子", 1, 3, AttackProfile.Melee()), 3, 2, Facing.Down);
            ai.OnBigRoundStart();
            foe.OnBigRoundStart();
            ai.OnSmallRoundStart();
            foe.OnSmallRoundStart();

            var aiDream = ai.Def.EmotionPool[0];
            ai.AddToHandOrSecond(aiDream);
            var aiPlan = SimpleAi.Plan(s9, ai, foe);
            Check("AI 会把梦境牌排进出牌", aiPlan.Any(a => a.Card == aiDream));

            var s10 = NewState();
            var auto = Spawn(s10, 1, CharacterLibrary.Warrior(), 3, 4, Facing.Up);
            auto.OnBigRoundStart();
            auto.OnSmallRoundStart();
            auto.GainEmotion(0, 3);
            var autoPick = EmotionDeck.AutoPick(auto);
            Check("AI 自动领牌走同一接口", autoPick != null
                && autoPick.Emotion == EmotionTag.Negative
                && auto.PendingEmotionCards == 0
                && (auto.Hand.Contains(autoPick) || auto.SecondZone.Contains(autoPick)));

            // 回合驱动器也在小回合结束统一领牌，无头跑也能拿到梦境牌
            var s11 = NewState();
            var runnerHero = Spawn(s11, 1, CharacterLibrary.Warrior(), 3, 5, Facing.Up);
            Spawn(s11, 2, CharacterLibrary.Archer(), 3, 1, Facing.Down);
            runnerHero.GainEmotion(3, 0);
            var runner = new BattleRunner(s11, _ => { });
            runner.RunBigRound((c, sr) => new List<PlannedAction>(), 1);
            Check("Runner 小回合结束统一领牌", runnerHero.PendingEmotionCards == 0
                && runnerHero.Hand.Count(c => c.IsDreamCard) == 1);

            Console.WriteLine();
            Console.WriteLine(passes == checks ? "全部通过" : $"失败 {checks - passes} 项");
        }

        private static CardDef MoodCard(string id, string name, EmotionTag tag, int min)
            => new CardDef
            {
                Id = id,
                Name = name,
                Kind = CardKind.Skill,
                SpeedCost = 1,
                Emotion = tag,
                MinEmotion = min
            };

        /// <summary>精准攻击：贴身也要能迎击，背对飞行物则不行</summary>
        private static void RunPrecise2()
        {
            for (int dist = 1; dist <= 4; dist++)
            {
                var state = NewState();
                var melee = Spawn(state, 1, CharacterLibrary.Warrior(), 3, 5, Facing.Up);
                var archer = Spawn(state, 2, CharacterLibrary.Archer(), 3, 5 - dist, Facing.Down);
                melee.OnBigRoundStart();
                archer.OnBigRoundStart();
                melee.OnSmallRoundStart();
                archer.OnSmallRoundStart();

                var plan = new List<PlannedAction>();
                Add(plan, melee, CardLibrary.Attack, Facing.Up);
                Add(plan, archer, CardLibrary.Attack, Facing.Down);

                var res = ActionRoundResolver.Resolve(state, plan, 1);
                bool precise = res.Log.Exists(l => l.Contains("精准"));
                Check($"距离 {dist} 触发精准攻击", precise);
            }

            // 背对时：交点只有近战自己脚下那一格，不算迎击
            var s2 = NewState();
            var back = Spawn(s2, 1, CharacterLibrary.Warrior(), 3, 5, Facing.Down);
            var archer2 = Spawn(s2, 2, CharacterLibrary.Archer(), 3, 3, Facing.Down);
            back.OnBigRoundStart();
            archer2.OnBigRoundStart();
            back.OnSmallRoundStart();
            archer2.OnSmallRoundStart();

            var p2 = new List<PlannedAction>();
            Add(p2, back, CardLibrary.Attack, Facing.Down);
            Add(p2, archer2, CardLibrary.Attack, Facing.Down);
            var r2 = ActionRoundResolver.Resolve(s2, p2, 1);
            Check("背对时不迎击", !r2.Log.Exists(l => l.Contains("精准")));

            // 攻击只有四个正方向，斜向要声明
            var s3 = NewState();
            var diag = Spawn(s3, 1, CharacterLibrary.Warrior(), 3, 5, Facing.Up);
            var diagFoe = Spawn(s3, 2, CharacterLibrary.Archer(), 4, 4, Facing.Down);
            diag.OnBigRoundStart();
            diagFoe.OnBigRoundStart();
            diag.OnSmallRoundStart();
            diagFoe.OnSmallRoundStart();

            var p3 = new List<PlannedAction>();
            Add(p3, diag, CardLibrary.Attack, Facing.UpRight);
            var r3 = ActionRoundResolver.Resolve(s3, p3, 1);
            Check("斜向攻击没声明就不出手", diagFoe.Hp == diagFoe.Panel.MaxHp);
            Check("斜向攻击被拒会写原因", r3.Log.Exists(l => l.Contains("斜向攻击没被声明")));

            // 声明了斜向攻击的角色可以
            var oddDef = Define("odd", "斜打者", 4, 3, AttackProfile.Melee());
            oddDef.AllowsDiagonalAttack = true;
            var s3b = NewState();
            var odd = Spawn(s3b, 1, oddDef, 3, 5, Facing.Up);
            var oddFoe = Spawn(s3b, 2, CharacterLibrary.Archer(), 4, 4, Facing.Down);
            odd.OnBigRoundStart();
            oddFoe.OnBigRoundStart();
            odd.OnSmallRoundStart();
            oddFoe.OnSmallRoundStart();

            var p3b = new List<PlannedAction>();
            Add(p3b, odd, CardLibrary.Attack, Facing.UpRight);
            ActionRoundResolver.Resolve(s3b, p3b, 1);
            Check("声明了斜向攻击就能打中斜角", oddFoe.Hp < oddFoe.Panel.MaxHp);

            // 预览范围跟真实攻击同一套：含自己脚下，沿朝向延伸
            var s4 = NewState();
            var pv = Spawn(s4, 1, CharacterLibrary.Warrior(), 3, 5, Facing.Up);
            var preview = ActionRoundResolver.PreviewCells(s4, pv, CardLibrary.Attack, Facing.Up);
            Check("预览范围含自己脚下", preview.Contains(pv.Pos));
            Check("预览范围沿朝向延伸两格", preview.Contains(new GridPos(3, 4)) && preview.Contains(new GridPos(3, 3)));
            Check("预览范围不会跑到身后", !preview.Contains(new GridPos(3, 6)));

            Console.WriteLine();
            Console.WriteLine(passes == checks ? "全部通过" : $"失败 {checks - passes} 项");
        }

        /// <summary>源格方向标签，以及拼刀/精准的标签相对判定</summary>
        private static void RunTagRelative()
        {
            bool HasClash(Facing aFace, Facing bFace)
            {
                var state = NewState();
                var a = Spawn(state, 1, Define("a", "甲", 4, 3, AttackProfile.Melee()), 3, 3, aFace);
                var b = Spawn(state, 2, Define("b", "乙", 4, 3, AttackProfile.Melee()), 4, 3, bFace);
                var actions = new List<PlannedAction>
                {
                    new PlannedAction { Actor = a, Card = CardLibrary.Attack, Facing = aFace, Priority = ActionPriority.Attack },
                    new PlannedAction { Actor = b, Card = CardLibrary.Attack, Facing = bFace, Priority = ActionPriority.Attack }
                };
                var res = ActionRoundResolver.Resolve(state, actions, 1);
                return res.Log.Exists(l => l.Contains("拼刀"));
            }

            Check("相邻 Forward 面对面，有相对标签，能拼刀", HasClash(Facing.Right, Facing.Left));
            Check("相邻 Forward 同向，没有相对标签，不拼刀", !HasClash(Facing.Right, Facing.Right));

            RoundResult CastAtSource(bool withBlock, Facing guard, out Combatant victim)
            {
                var state = NewState();
                var caster = Spawn(state, 1, Define("caster", "施法者", 4, 3, AttackProfile.Melee()), 0, 0, Facing.Right);
                victim = Spawn(state, 2, Define("victim", "目标", 4, 3, AttackProfile.Melee()), 3, 3, Facing.Left);
                var spell = new CardDef
                {
                    Id = "test_spell",
                    Name = "测试法术",
                    Kind = CardKind.Attack,
                    SpeedCost = 0,
                    UsesFacing = false,
                    OwnAttack = new AttackProfile
                    {
                        Kind = AttackKind.Spell,
                        Shape = ShapeKind.Around,
                        Distance = 0,
                        RequiresFacing = false,
                        Hit = HitPolicy.All
                    }
                };

                var actions = new List<PlannedAction>();
                if (withBlock)
                {
                    actions.Add(new PlannedAction
                    {
                        Actor = victim,
                        Card = CardLibrary.Block,
                        Facing = guard,
                        Priority = ActionPriority.Block
                    });
                }

                actions.Add(new PlannedAction
                {
                    Actor = caster,
                    Card = spell,
                    Facing = Facing.Right,
                    TargetCell = victim.Pos,
                    Priority = ActionPriority.Attack
                });

                return ActionRoundResolver.Resolve(state, actions, 1);
            }

            Facing[] guardFaces = { Facing.Up, Facing.Down, Facing.Left, Facing.Right };
            for (int i = 0; i < guardFaces.Length; i++)
            {
                var guard = guardFaces[i];
                var res = CastAtSource(true, guard, out var blocked);
                Check($"法师源格四向标签，{guard} 方向也能格挡", res.Log.Exists(l => l.Contains("格挡成功")));
                Check($"源格被挡不扣血（{guard}）", blocked.Hp == blocked.Panel.MaxHp);
                Check($"源格被挡仍能生成弹反（{guard}）", res.ExtraActions.Count == 1);
            }

            var damageRes = CastAtSource(false, Facing.Up, out var damaged);
            Check("源格上的目标也吃伤害", damaged.Hp < damaged.Panel.MaxHp);
            Check("源格命中有攻击事件", damageRes.Attacks.Exists(e => e.From == damaged.Pos && e.To == damaged.Pos));

            Console.WriteLine();
            Console.WriteLine(passes == checks ? "全部通过" : $"失败 {checks - passes} 项");
        }

        /// <summary>伤害标签：黑常规、灰减半、红不可格挡不可拼刀；标签逐格、源格也算</summary>
        private static void RunDamageTag()
        {
            var black = AttackProfile.Melee();
            var blackLong = new AttackProfile
            {
                Kind = AttackKind.Melee,
                Shape = ShapeKind.Forward,
                Distance = 2,
                Hit = HitPolicy.First
            };
            var grayFront = new AttackProfile
            {
                Kind = AttackKind.Melee,
                Shape = ShapeKind.Forward,
                Distance = 1,
                Hit = HitPolicy.First,
                CellDamageTags = new[] { new CellDamageTag(0, -1, DamageTag.Gray) }
            };
            var grayAroundFront = new AttackProfile
            {
                Kind = AttackKind.Melee,
                Shape = ShapeKind.Around,
                Distance = 1,
                Hit = HitPolicy.All,
                CellDamageTags = new[] { new CellDamageTag(0, -1, DamageTag.Gray) }
            };
            var red = new AttackProfile
            {
                Kind = AttackKind.Melee,
                Shape = ShapeKind.Forward,
                Distance = 1,
                Hit = HitPolicy.First,
                DefaultDamageTag = DamageTag.Red
            };
            var redLong = new AttackProfile
            {
                Kind = AttackKind.Melee,
                Shape = ShapeKind.Forward,
                Distance = 2,
                Hit = HitPolicy.First,
                DefaultDamageTag = DamageTag.Red
            };
            var grayLong = new AttackProfile
            {
                Kind = AttackKind.Melee,
                Shape = ShapeKind.Forward,
                Distance = 2,
                Hit = HitPolicy.First,
                DefaultDamageTag = DamageTag.Gray
            };

            // 1. 黑格：9 点照常打
            var s1 = NewState();
            var a1 = Spawn(s1, 1, Define("a", "甲", 3, 3, black), 3, 4, Facing.Up);
            var d1 = Spawn(s1, 2, Define("d", "靶子", 1, 3, AttackProfile.Melee()), 3, 3, Facing.Down);
            int hp1 = d1.Hp;
            var r1 = ActionRoundResolver.Resolve(s1, new List<PlannedAction>
            {
                new PlannedAction { Actor = a1, Card = CardLibrary.Attack, Facing = Facing.Up }
            }, 1);
            Check("黑格按原伤害结算（9）", d1.Hp == hp1 - 9);
            Check("黑格命中事件带黑标签", r1.Attacks.Exists(e => e.TargetId == d1.Id && e.Tag == DamageTag.Black && e.Damage == 9));

            // 2. 灰格：9 减半向下取整成 4
            var s2 = NewState();
            var a2 = Spawn(s2, 1, Define("a", "甲", 3, 3, grayFront), 3, 4, Facing.Up);
            var d2 = Spawn(s2, 2, Define("d", "靶子", 1, 3, AttackProfile.Melee()), 3, 3, Facing.Down);
            int hp2 = d2.Hp;
            var r2 = ActionRoundResolver.Resolve(s2, new List<PlannedAction>
            {
                new PlannedAction { Actor = a2, Card = CardLibrary.Attack, Facing = Facing.Up }
            }, 1);
            Check("灰格伤害 9→4，向下取整", d2.Hp == hp2 - 4);
            Check("灰格命中事件带灰标签", r2.Attacks.Exists(e => e.TargetId == d2.Id && e.Tag == DamageTag.Gray && e.Damage == 4));
            Check("灰格减半会写日志", r2.Log.Exists(l => l.Contains("灰色标签")));

            // 3. 标签坐标跟朝向一起转：朝右时 (0,-1) 应转到 (1,0)
            var s3 = NewState();
            var a3 = Spawn(s3, 1, Define("a", "甲", 3, 3, grayFront), 2, 3, Facing.Right);
            var d3 = Spawn(s3, 2, Define("d", "靶子", 1, 3, AttackProfile.Melee()), 3, 3, Facing.Left);
            int hp3 = d3.Hp;
            ActionRoundResolver.Resolve(s3, new List<PlannedAction>
            {
                new PlannedAction { Actor = a3, Card = CardLibrary.Attack, Facing = Facing.Right }
            }, 1);
            Check("灰格标签随攻击朝向旋转", d3.Hp == hp3 - 4);

            // 4. 同一次范围攻击：灰格 4、黑格 9，可以不同
            var s4 = NewState();
            var a4 = Spawn(s4, 1, Define("sweep", "横扫者", 3, 3, grayAroundFront), 3, 4, Facing.Up);
            var front4 = Spawn(s4, 2, Define("front", "前靶", 1, 3, AttackProfile.Melee()), 3, 3, Facing.Down);
            var side4 = Spawn(s4, 3, Define("side", "侧靶", 1, 3, AttackProfile.Melee()), 4, 4, Facing.Left);
            int frontHp4 = front4.Hp;
            int sideHp4 = side4.Hp;
            var r4 = ActionRoundResolver.Resolve(s4, new List<PlannedAction>
            {
                new PlannedAction { Actor = a4, Card = CardLibrary.Attack, Facing = Facing.Up }
            }, 1);
            Check("同一攻击前格是灰，吃 4", front4.Hp == frontHp4 - 4);
            Check("同一攻击侧格是黑，吃 9", side4.Hp == sideHp4 - 9);
            Check("同一攻击里黑灰标签都进了命中事件",
                r4.Attacks.Exists(e => e.TargetId == front4.Id && e.Tag == DamageTag.Gray && e.Damage == 4)
                && r4.Attacks.Exists(e => e.TargetId == side4.Id && e.Tag == DamageTag.Black && e.Damage == 9));

            // 5. 源格也有伤害标签：指定敌人所在格直接命中，源格是灰就减半
            var s5 = NewState();
            var caster5 = Spawn(s5, 1, Define("caster", "施法者", 3, 3, AttackProfile.Melee()), 0, 0, Facing.Right);
            var d5 = Spawn(s5, 2, Define("d", "靶子", 1, 3, AttackProfile.Melee()), 3, 3, Facing.Left);
            var graySourceSpell = new CardDef
            {
                Id = "test_gray_source_spell",
                Name = "灰色源格法术",
                Kind = CardKind.Attack,
                SpeedCost = 0,
                UsesFacing = false,
                OwnAttack = new AttackProfile
                {
                    Kind = AttackKind.Spell,
                    Shape = ShapeKind.Around,
                    Distance = 0,
                    RequiresFacing = false,
                    Hit = HitPolicy.All,
                    CellDamageTags = new[] { new CellDamageTag(0, 0, DamageTag.Gray) }
                }
            };
            int hp5 = d5.Hp;
            var r5 = ActionRoundResolver.Resolve(s5, new List<PlannedAction>
            {
                new PlannedAction
                {
                    Actor = caster5,
                    Card = graySourceSpell,
                    Facing = Facing.Right,
                    TargetCell = d5.Pos
                }
            }, 1);
            Check("源格也是灰：直接命中伤害 9→4", d5.Hp == hp5 - 4);
            Check("源格命中事件 From=To，标签是灰",
                r5.Attacks.Exists(e => e.TargetId == d5.Id && e.From == d5.Pos && e.To == d5.Pos && e.Tag == DamageTag.Gray));

            // 6. 灰格减半和后续轮格挡减半叠加：9→4→2
            var s6 = NewState();
            var blocker6 = Spawn(s6, 1, Define("blocker", "盾兵", 1, 3, AttackProfile.Melee()), 3, 3, Facing.Down);
            var attacker6 = Spawn(s6, 2, Define("attacker", "剑士", 3, 3, grayFront), 3, 4, Facing.Up);
            ActionRoundResolver.Resolve(s6, new List<PlannedAction>
            {
                new PlannedAction
                {
                    Actor = blocker6,
                    Card = CardLibrary.Block,
                    Facing = Facing.Down,
                    Priority = ActionPriority.Block
                }
            }, 1);
            int hp6 = blocker6.Hp;
            var r6 = ActionRoundResolver.Resolve(s6, new List<PlannedAction>
            {
                new PlannedAction { Actor = attacker6, Card = CardLibrary.Attack, Facing = Facing.Up }
            }, 2);
            Check("灰格减半与后续轮格挡叠加（9→4→2）", blocker6.Hp == hp6 - 2);
            Check("叠加时日志有格挡减半", r6.Log.Exists(l => l.Contains("格挡生效")));

            // 7. 红格：贴上，格挡挡不住、不弹反
            var s7 = NewState();
            var blocker7 = Spawn(s7, 1, Define("blocker", "盾兵", 1, 3, AttackProfile.Melee()), 3, 3, Facing.Down);
            var attacker7 = Spawn(s7, 2, Define("attacker", "红刃", 3, 3, red), 3, 4, Facing.Up);
            int hp7 = blocker7.Hp;
            var r7 = ActionRoundResolver.Resolve(s7, new List<PlannedAction>
            {
                new PlannedAction
                {
                    Actor = blocker7,
                    Card = CardLibrary.Block,
                    Facing = Facing.Down,
                    Priority = ActionPriority.Block
                },
                new PlannedAction { Actor = attacker7, Card = CardLibrary.Attack, Facing = Facing.Up }
            }, 1);
            Check("红格不可格挡，满伤 9", blocker7.Hp == hp7 - 9);
            Check("红格命中后格挡结束", !blocker7.IsBlocking);
            Check("红格命中不触发弹反", r7.ExtraActions.Count == 0);
            Check("红格命中事件带红标签且没被挡",
                r7.Attacks.Exists(e => e.TargetId == blocker7.Id && e.Tag == DamageTag.Red && !e.Blocked && e.Damage == 9));

            // 8. 红格打不出拼刀：黑近战和红近战范围重叠，两边照常结算
            var s8 = NewState();
            var a8 = Spawn(s8, 1, Define("a", "黑刃", 3, 3, blackLong), 3, 3, Facing.Right);
            var b8 = Spawn(s8, 2, Define("b", "红刃", 3, 3, redLong), 5, 3, Facing.Left);
            int hpA8 = a8.Hp;
            int hpB8 = b8.Hp;
            var r8 = ActionRoundResolver.Resolve(s8, new List<PlannedAction>
            {
                new PlannedAction { Actor = a8, Card = CardLibrary.Attack, Facing = Facing.Right },
                new PlannedAction { Actor = b8, Card = CardLibrary.Attack, Facing = Facing.Left }
            }, 1);
            Check("红格不与黑近战拼刀", !r8.Log.Exists(l => l.Contains("拼刀")));
            Check("红黑对砍两边都结算", a8.Hp == hpA8 - 9 && b8.Hp == hpB8 - 9);

            // 9. 灰格不参与拼刀：两边照常结算，灰刃命中减半
            var s9 = NewState();
            var a9 = Spawn(s9, 1, Define("a", "黑刃", 3, 3, blackLong), 3, 3, Facing.Right);
            var b9 = Spawn(s9, 2, Define("b", "灰刃", 3, 3, grayLong), 5, 3, Facing.Left);
            int hpA9 = a9.Hp;
            int hpB9 = b9.Hp;
            var r9 = ActionRoundResolver.Resolve(s9, new List<PlannedAction>
            {
                new PlannedAction { Actor = a9, Card = CardLibrary.Attack, Facing = Facing.Right },
                new PlannedAction { Actor = b9, Card = CardLibrary.Attack, Facing = Facing.Left }
            }, 1);
            Check("灰格不参与拼刀", !r9.Log.Exists(l => l.Contains("拼刀")));
            Check("灰格不拼刀时两边照常结算（灰刃命中 4）", a9.Hp == hpA9 - 4 && b9.Hp == hpB9 - 9);

            // 10. 灰格不参与精准攻击：飞行物照常命中
            var s10 = NewState();
            var melee10 = Spawn(s10, 1, Define("melee", "灰剑士", 3, 3, grayLong), 3, 4, Facing.Up);
            var archer10 = Spawn(s10, 2, Define("archer", "弓手", 3, 3, AttackProfile.Line(3)), 3, 1, Facing.Down);
            int meleeHp10 = melee10.Hp;
            var r10 = ActionRoundResolver.Resolve(s10, new List<PlannedAction>
            {
                new PlannedAction { Actor = melee10, Card = CardLibrary.Attack, Facing = Facing.Up },
                new PlannedAction { Actor = archer10, Card = CardLibrary.Attack, Facing = Facing.Down }
            }, 1);
            Check("灰格不参与精准攻击", !r10.Log.Exists(l => l.Contains("精准")));
            Check("灰格不精准时飞行物照常命中", melee10.Hp == meleeHp10 - 9);

            // 11. 格挡放在最后：灰格先减半，受伤加成先算，最后才格挡减半
            var s11 = NewState();
            var blocker11 = Spawn(s11, 1, Define("blocker", "盾兵", 1, 3, AttackProfile.Melee()), 3, 3, Facing.Down);
            var attacker11 = Spawn(s11, 2, Define("attacker", "剑士", 9, 3, grayFront), 3, 4, Facing.Up);
            blocker11.AddStatus(new StatusDef
            {
                Id = "test_frail",
                Name = "脆弱",
                Kind = StatusKind.Debuff,
                Duration = 2,
                Mod = new StatMod { DamageTakenPercent = 150 }
            });
            ActionRoundResolver.Resolve(s11, new List<PlannedAction>
            {
                new PlannedAction
                {
                    Actor = blocker11,
                    Card = CardLibrary.Block,
                    Facing = Facing.Down,
                    Priority = ActionPriority.Block
                }
            }, 1);
            int hp11 = blocker11.Hp;
            ActionRoundResolver.Resolve(s11, new List<PlannedAction>
            {
                new PlannedAction { Actor = attacker11, Card = CardLibrary.Attack, Facing = Facing.Up }
            }, 2);
            Check("格挡最后结算：15→灰7→受伤加成10→格挡5", blocker11.Hp == hp11 - 5);

            // 12. 默认标签：投掷物自动红，没写的近战是黑
            Check("投掷物自动按红算",
                AttackResolver.DamageTagAt(AttackProfile.Thrown(3), new GridPos(3, 1), Facing.Down, new GridPos(3, 3)) == DamageTag.Red);
            Check("没写标签的近战按黑算",
                AttackResolver.DamageTagAt(black, new GridPos(3, 4), Facing.Up, new GridPos(3, 3)) == DamageTag.Black);

            Console.WriteLine();
            Console.WriteLine(passes == checks ? "全部通过" : $"失败 {checks - passes} 项");
        }

        private static Combatant NearestEnemy(BattleState state, Combatant self)
        {
            Combatant best = null;
            int bestD = int.MaxValue;

            foreach (var other in state.Combatants)
            {
                if (!other.Alive || other.Id == self.Id) continue;
                int d = self.Pos.ChebyshevDistance(other.Pos);
                if (d < bestD)
                {
                    bestD = d;
                    best = other;
                }
            }

            return best;
        }

        private static IList<PlannedAction> PlanBoth(Combatant c, Facing first, Facing second)
        {
            var list = new List<PlannedAction>();
            var facing = c.Id == 1 ? first : second;
            Add(list, c, CardLibrary.Attack, facing);
            Add(list, c, CardLibrary.Attack, facing);
            return list;
        }

        // ------------------------------------------------------------ 脚本

        private static IList<PlannedAction> PlanDuel(Combatant c, int smallRound)
        {
            var list = new List<PlannedAction>();

            if (c.Id == 1)
            {
                Add(list, c, CardLibrary.Block, Facing.Up);
                Add(list, c, CardLibrary.Move, Facing.Up);
                Add(list, c, CardLibrary.Attack, Facing.Up);
            }
            else
            {
                Add(list, c, CardLibrary.Attack, Facing.Down);
                Add(list, c, CardLibrary.Attack, Facing.Down);
            }

            return list;
        }

        private static IList<PlannedAction> PlanAttackOnly(Combatant c)
        {
            var list = new List<PlannedAction>();
            var facing = c.Id == 1 ? Facing.Up : Facing.Down;
            Add(list, c, CardLibrary.Attack, facing);
            Add(list, c, CardLibrary.Attack, facing);
            return list;
        }

        // ------------------------------------------------------------ 工具

        private static BattleState NewState() => new BattleState(GridMap.CreateDefault());

        private static CharacterDef Define(string id, string name, int strength, int agility, AttackProfile attack)
            => new CharacterDef
            {
                Id = id,
                Name = name,
                BaseStats = new Stats(strength, 3, agility, 0),
                BasicAttack = attack
            };

        private static Combatant Spawn(BattleState state, int id, CharacterDef def, int x, int y, Facing facing)
        {
            var c = new Combatant(id, def) { Pos = new GridPos(x, y), Facing = facing };
            state.Add(c);
            return c;
        }

        private static void Banner(BattleState state)
        {
            foreach (var c in state.Combatants)
                Console.WriteLine($"{c}  {c.Panel}  HP {c.Hp}  @ {c.Pos}  朝向 {c.Facing}");
            Console.WriteLine();
        }

        private static void Summary(BattleState state, params Combatant[] units)
        {
            Console.WriteLine();
            Console.WriteLine($"对局结束: {state.IsOver}");
            foreach (var u in units) Console.WriteLine($"{u} HP {u.Hp} @ {u.Pos}");
        }

        private static void Add(List<PlannedAction> list, Combatant c, CardDef card, Facing facing)
        {
            // 统一走 SimpleAi，别在这里再抄一份占槽逻辑
            SimpleAi.AddCard(list, c, card, facing);
        }

        /// <summary>直接造一个动作。情感测试关心结算事件，不走手牌/槽位那套</summary>
        private static PlannedAction Act(Combatant c, CardDef card, Facing facing,
            ActionPriority priority = ActionPriority.Attack, GridPos? target = null)
        {
            return new PlannedAction
            {
                Actor = c,
                Card = card,
                Facing = facing,
                Priority = priority,
                TargetCell = target ?? GridPos.Invalid
            };
        }
    }
}
