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
        private static void Main()
        {
            Console.OutputEncoding = Encoding.UTF8;

            var map = GridMap.CreateDefault();
            var state = new BattleState(map);

            var meleeDef = new CharacterDef
            {
                Id = "swordsman",
                Name = "剑士",
                BaseStats = new Stats(4, 3, 3, 0),
                BasicAttack = AttackProfile.Melee()
            };

            var archerDef = new CharacterDef
            {
                Id = "archer",
                Name = "弓手",
                BaseStats = new Stats(2, 3, 4, 0),
                BasicAttack = AttackProfile.Line(3)
            };

            var melee = new Combatant(1, meleeDef) { Pos = new GridPos(3, 4), Facing = Facing.Up };
            var archer = new Combatant(2, archerDef) { Pos = new GridPos(3, 1), Facing = Facing.Down };

            state.Add(melee);
            state.Add(archer);

            Console.WriteLine($"剑士  {melee.Panel}  HP {melee.Hp}  @ {melee.Pos}");
            Console.WriteLine($"弓手  {archer.Panel}  HP {archer.Hp}  @ {archer.Pos}");
            Console.WriteLine();

            var runner = new BattleRunner(state, Console.WriteLine);
            runner.RunBigRound(Plan);

            Console.WriteLine();
            Console.WriteLine($"对局结束: {state.IsOver}");
            Console.WriteLine($"剑士 HP {melee.Hp} @ {melee.Pos}");
            Console.WriteLine($"弓手 HP {archer.Hp} @ {archer.Pos}");
        }

        private static IList<PlannedAction> Plan(Combatant c, int smallRound)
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
