using System;
using System.Collections.Generic;
using System.Text;
using Tianqi.Core.Ai;
using Tianqi.Core.Battle;
using Tianqi.Core.Cards;
using Tianqi.Core.Grid;

namespace Tianqi.ConsoleApp
{
    /// <summary>热座交互：玩家在终端出牌，对面是 SimpleAi</summary>
    internal static class Interactive
    {
        public static void Run(int maxBigRounds = 3)
        {
            var state = new BattleState(GridMap.CreateDefault());

            var playerDef = new CharacterDef
            {
                Id = "player",
                Name = "你",
                BaseStats = new Stats(4, 3, 3, 0),
                BasicAttack = AttackProfile.Melee()
            };

            var aiDef = new CharacterDef
            {
                Id = "ai",
                Name = "白雨",
                BaseStats = new Stats(2, 3, 4, 0),
                BasicAttack = AttackProfile.Line(3)
            };

            var player = new Combatant(1, playerDef) { Pos = new GridPos(3, 5), Facing = Facing.Up };
            var ai = new Combatant(2, aiDef) { Pos = new GridPos(3, 1), Facing = Facing.Down };

            state.Add(player);
            state.Add(ai);

            Console.WriteLine($"你    ：{player.Panel}  HP {player.Hp}  近战一格");
            Console.WriteLine($"白雨  ：{ai.Panel}  HP {ai.Hp}  直线三格");
            Console.WriteLine();

            var runner = new BattleRunner(state, line => Console.WriteLine("    " + line));

            while (!state.IsOver && state.BigRound <= maxBigRounds)
            {
                Console.WriteLine();
                Console.WriteLine($"########## 大回合 {state.BigRound} ##########");
                PrintMap(state, player, ai);

                runner.RunBigRound((c, sr) =>
                {
                    if (c.Id == 2) return SimpleAi.Plan(state, c, player);
                    return PlanPlayer(state, c, sr, ai);
                });
            }

            Console.WriteLine();
            if (state.IsOver) Console.WriteLine(player.Alive ? "你赢了" : "你被击倒");
            else Console.WriteLine("大回合用尽，对局结束");

            Console.WriteLine($"你 HP {player.Hp}   白雨 HP {ai.Hp}");
        }

        private static IList<PlannedAction> PlanPlayer(BattleState state, Combatant c, int sr, Combatant enemy)
        {
            var list = new List<PlannedAction>();

            // 手牌快照，序号固定，不因为出牌而重排
            var original = new List<CardDef>(c.Hand);
            var used = new bool[original.Count];

            Console.WriteLine();
            Console.WriteLine($"--- 小回合 {sr} ---");
            Console.WriteLine($"你 {c.Pos} 朝 {c.Facing}    白雨 {enemy.Pos}");
            Console.WriteLine($"速度 {c.SpeedLeft}/{c.Panel.Speed}    槽位 {c.UsedSlots}");
            Console.WriteLine("输入「序号 方向」，直接回车结束。方向 up/down/left/right/up-left 这样写");

            while (true)
            {
                ShowHand(original, used);
                Console.Write("> ");

                var line = Console.ReadLine();
                if (line == null || line.Trim().Length == 0) break;

                var parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);

                if (!int.TryParse(parts[0], out int idx) || idx < 1 || idx > original.Count)
                {
                    Console.WriteLine("序号不对");
                    continue;
                }

                if (used[idx - 1])
                {
                    Console.WriteLine("这张已经排过了");
                    continue;
                }

                var card = original[idx - 1];
                var facing = c.Facing;

                if (parts.Length > 1 && !TryParseFacing(parts[1], out facing))
                {
                    Console.WriteLine("方向不认识");
                    continue;
                }

                if (!AddCard(list, c, card, facing))
                {
                    Console.WriteLine("打不出：速度不够或者槽位占满");
                    continue;
                }

                used[idx - 1] = true;
                Console.WriteLine($"  排入 {card.Name} 朝 {facing}，剩余速度 {c.SpeedLeft}");
            }

            return list;
        }

        private static void ShowHand(List<CardDef> hand, bool[] used)
        {
            var sb = new StringBuilder("手牌：");
            for (int i = 0; i < hand.Count; i++)
            {
                if (i > 0) sb.Append("  ");
                sb.Append($"{i + 1}.{hand[i].Name}({hand[i].SpeedCost})");
                if (used[i]) sb.Append("[已排]");
            }
            Console.WriteLine(sb.ToString());
        }

        private static void PrintMap(BattleState state, Combatant player, Combatant ai)
        {
            for (int y = 0; y < state.Map.Height; y++)
            {
                var sb = new StringBuilder("  ");
                for (int x = 0; x < state.Map.Width; x++)
                {
                    var p = new GridPos(x, y);
                    if (p == player.Pos) sb.Append(" 你");
                    else if (p == ai.Pos) sb.Append(" 雨");
                    else sb.Append(" · ");
                }
                Console.WriteLine(sb.ToString());
            }
        }

        private static bool TryParseFacing(string s, out Facing facing)
        {
            switch (s.ToLowerInvariant())
            {
                case "u": case "up": facing = Facing.Up; return true;
                case "d": case "down": facing = Facing.Down; return true;
                case "l": case "left": facing = Facing.Left; return true;
                case "r": case "right": facing = Facing.Right; return true;
                case "ul": case "up-left": case "upleft": facing = Facing.UpLeft; return true;
                case "ur": case "up-right": case "upright": facing = Facing.UpRight; return true;
                case "dl": case "down-left": case "downleft": facing = Facing.DownLeft; return true;
                case "dr": case "down-right": case "downright": facing = Facing.DownRight; return true;
                default: facing = Facing.Up; return false;
            }
        }

        private static bool AddCard(List<PlannedAction> list, Combatant c, CardDef card, Facing facing)
        {
            if (!c.CanPaySpeed(card.SpeedCost)) return false;
            if (!c.TakeFromHand(card)) return false;

            if (!c.TryReserveSlots(card, out _))
            {
                c.AddToHandOrSecond(card);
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
                Priority = CardPriority.Of(card)
            });

            return true;
        }
    }
}
