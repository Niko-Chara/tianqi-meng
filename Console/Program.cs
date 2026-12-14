using System;
using System.Collections.Generic;
using System.Text;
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
            if (!c.CanPaySpeed(card.SpeedCost)) return;
            if (!c.TryReserveSlots(card, out _)) return;

            c.SpeedLeft -= card.SpeedCost;
            list.Add(new PlannedAction
            {
                Actor = c,
                Card = card,
                Facing = facing,
                Priority = PriorityOf(card)
            });
        }

        private static ActionPriority PriorityOf(CardDef card)
        {
            switch (card.Kind)
            {
                case CardKind.Move: return ActionPriority.Move;
                case CardKind.Block: return ActionPriority.Block;
                case CardKind.Attack: return ActionPriority.Attack;
                default: return ActionPriority.Move;
            }
        }
    }
}
