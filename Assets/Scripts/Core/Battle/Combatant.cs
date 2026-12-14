using Tianqi.Core.Cards;
using Tianqi.Core.Grid;

namespace Tianqi.Core.Battle
{
    /// <summary>角色在对局中的实例</summary>
    public sealed class Combatant
    {
        public readonly int Id;
        public readonly CharacterDef Def;

        public Stats Stats;
        public Panel Panel;
        public int Hp;
        public int San;

        public GridPos Pos;
        public Facing Facing;

        /// <summary>大回合速度池的余额</summary>
        public int SpeedLeft;

        /// <summary>本小回合已占用的槽位</summary>
        public SlotMask UsedSlots;

        /// <summary>格挡悬挂中</summary>
        public bool IsBlocking;

        /// <summary>格挡朝哪个方向</summary>
        public Facing BlockFacing;

        /// <summary>格挡是在第几个行动轮打出的，用于区分「当轮」和「后续轮」</summary>
        public int BlockCastRound = -1;

        public bool Alive => Hp > 0;

        public Combatant(int id, CharacterDef def)
        {
            Id = id;
            Def = def;
            Stats = def.BaseStats;
            Panel = Panel.FromStats(Stats);
            Hp = Panel.MaxHp;
            SpeedLeft = Panel.Speed;
        }

        /// <summary>大回合开始：重置速度池</summary>
        public void OnBigRoundStart()
        {
            SpeedLeft = Panel.Speed;
        }

        /// <summary>小回合开始：清空槽位，格挡不跨小回合</summary>
        public void OnSmallRoundStart()
        {
            UsedSlots = SlotMask.None;
            IsBlocking = false;
            BlockCastRound = -1;
        }

        /// <summary>尝试占槽。成功返回占用的槽位</summary>
        public bool TryReserveSlots(CardDef card, out SlotMask used)
        {
            used = SlotMask.None;
            if (card.SlotPatterns == null || card.SlotPatterns.Length == 0) return true;

            foreach (var pattern in card.SlotPatterns)
            {
                if ((UsedSlots & pattern) == 0)
                {
                    UsedSlots |= pattern;
                    used = pattern;
                    return true;
                }
            }
            return false;
        }

        public bool CanPaySpeed(int cost) => SpeedLeft >= cost;

        public override string ToString() => $"{Def.Name}#{Id}";
    }
}
