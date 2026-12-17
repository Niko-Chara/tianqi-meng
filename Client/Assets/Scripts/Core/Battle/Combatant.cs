using System.Collections.Generic;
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

        /// <summary>本小回合的手牌，每小回合开刷满</summary>
        public readonly List<CardDef> Hand = new List<CardDef>();

        /// <summary>开局选好的两个技能</summary>
        public readonly List<CardDef> Skills = new List<CardDef>();

        /// <summary>技能冷却，key 是技能 Id</summary>
        public readonly Dictionary<string, int> Cooldowns = new Dictionary<string, int>();

        /// <summary>自选的消耗牌，null 表示这个角色没带</summary>
        public CardDef ConsumableCard;

        /// <summary>本大回合还剩几张消耗牌可用</summary>
        public int ConsumableLeft = 3;

        /// <summary>假血，先于生命扣</summary>
        public int Shield;

        /// <summary>本小回合攻击后是否冲到攻击范围最远格</summary>
        public bool ChargeAttack;

        /// <summary>身上挂着的状态</summary>
        public readonly List<StatusInstance> Statuses = new List<StatusInstance>();

        /// <summary>身上装的装备，最多三个</summary>
        public readonly List<EquipmentDef> Equipment = new List<EquipmentDef>();

        public const int EquipmentSlots = 3;

        /// <summary>装一件装备。槽满或颜色不匹配则失败</summary>
        public bool TryEquip(EquipmentDef def)
        {
            if (def == null) return false;
            if (Equipment.Count >= EquipmentSlots) return false;
            Equipment.Add(def);
            return true;
        }

        /// <summary>算上状态加成后的攻击伤害</summary>
        public int EffectiveAttack
        {
            get
            {
                int v = Panel.Attack;
                for (int i = 0; i < Equipment.Count; i++) v += Equipment[i].Mod.Attack;
                for (int i = 0; i < Statuses.Count; i++) v += Statuses[i].Def.Mod.Attack * Statuses[i].Stacks;
                return v;
            }
        }

        /// <summary>算上状态与装备后的速度池上限</summary>
        public int EffectiveSpeed
        {
            get
            {
                int v = Panel.Speed;
                for (int i = 0; i < Equipment.Count; i++) v += Equipment[i].Mod.Speed;
                for (int i = 0; i < Statuses.Count; i++) v += Statuses[i].Def.Mod.Speed * Statuses[i].Stacks;
                return v;
            }
        }

        /// <summary>算上状态后的受伤百分比，100 为正常；先并入总伤害，格挡最后再减半</summary>
        public int DamageTakenPercent
        {
            get
            {
                int v = 100;
                for (int i = 0; i < Statuses.Count; i++)
                    v = v * Statuses[i].Def.Mod.DamageTakenPercent / 100;
                return v;
            }
        }

        /// <summary>每大回合的消耗牌总数</summary>
        public int ConsumablePerBigRound = 3;

        /// <summary>手上同时最多几张消耗牌</summary>
        public int MaxConsumablesInHand = 2;

        /// <summary>大回合开始：重置速度池与消耗牌</summary>
        public void OnBigRoundStart()
        {
            SpeedLeft = EffectiveSpeed;
            ConsumableLeft = ConsumablePerBigRound;
        }

        /// <summary>小回合开始：清槽位、断格挡、扣状态、补手牌</summary>
        public void OnSmallRoundStart()
        {
            UsedSlots = SlotMask.None;
            IsBlocking = false;
            BlockCastRound = -1;
            ChargeAttack = false;
            TickStatuses();
            RefillHand();
        }

        /// <summary>挂状态，同 Id 叠层并刷新时长</summary>
        public void AddStatus(StatusDef def, int stacks = 1)
        {
            if (def == null) return;

            for (int i = 0; i < Statuses.Count; i++)
            {
                var s = Statuses[i];
                if (s.Def.Id != def.Id) continue;

                s.Stacks += stacks;
                if (s.Stacks > def.MaxStacks) s.Stacks = def.MaxStacks;
                s.RoundsLeft = def.Duration;
                return;
            }

            Statuses.Add(new StatusInstance
            {
                Def = def,
                Stacks = stacks,
                RoundsLeft = def.Duration
            });
        }

        public void RemoveStatus(string id)
        {
            for (int i = Statuses.Count - 1; i >= 0; i--)
                if (Statuses[i].Def.Id == id) Statuses.RemoveAt(i);
        }

        public bool HasStatus(string id)
        {
            for (int i = 0; i < Statuses.Count; i++)
                if (Statuses[i].Def.Id == id) return true;
            return false;
        }

        /// <summary>每小回合扣一次状态时长</summary>
        public void TickStatuses()
        {
            for (int i = Statuses.Count - 1; i >= 0; i--)
            {
                var s = Statuses[i];
                if (s.Def.Duration <= 0) continue;
                s.RoundsLeft--;
                if (s.RoundsLeft <= 0) Statuses.RemoveAt(i);
            }
        }

        private void RefillHand()
        {
            Hand.Clear();
            Hand.Add(CardLibrary.Attack);
            Hand.Add(CardLibrary.Attack);
            Hand.Add(CardLibrary.Block);
            Hand.Add(CardLibrary.Rest);

            int moveCards = Def.MoveCards > 0 ? Def.MoveCards : 1;
            for (int i = 0; i < moveCards; i++) Hand.Add(CardLibrary.Move);

            // 技能：CD 归零才进手，否则这轮扣一格
            for (int i = 0; i < Skills.Count; i++)
            {
                var skill = Skills[i];
                Cooldowns.TryGetValue(skill.Id, out int cd);
                if (cd <= 0) Hand.Add(skill);
                else Cooldowns[skill.Id] = cd - 1;
            }

            // 消耗牌：手上补到上限，受本大回合余量限制
            if (ConsumableCard != null)
            {
                int n = ConsumableLeft < MaxConsumablesInHand ? ConsumableLeft : MaxConsumablesInHand;
                for (int i = 0; i < n; i++) Hand.Add(ConsumableCard);
            }
        }

        /// <summary>打出后进冷却</summary>
        public void PutOnCooldown(CardDef card)
        {
            if (card.Cooldown > 0) Cooldowns[card.Id] = card.Cooldown;
        }

        public bool TakeFromHand(CardDef card)
        {
            if (!Hand.Remove(card)) return false;
            if (card.Kind == CardKind.Consumable && ConsumableLeft > 0) ConsumableLeft--;
            return true;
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

        /// <summary>撤销一张已排入的牌：还手牌、退速度、退槽位、清冷却</summary>
        public void RefundCard(CardDef card, SlotMask taken)
        {
            if (card == null) return;

            Hand.Add(card);

            SpeedLeft += card.SpeedCost;
            if (SpeedLeft > EffectiveSpeed) SpeedLeft = EffectiveSpeed;

            if (taken != SlotMask.None) UsedSlots &= ~taken;

            if (card.Kind == CardKind.Consumable) ConsumableLeft++;
            if (card.Cooldown > 0) Cooldowns[card.Id] = 0;
        }

        public bool CanPaySpeed(int cost) => SpeedLeft >= cost;

        // ------------------------------------------------------------ 情感

        /// <summary>正面情感：打中人、格挡成功会涨</summary>
        public int PositiveEmotion;

        /// <summary>负面情感：被打、攻击落空、被化解会涨</summary>
        public int NegativeEmotion;

        /// <summary>当前情感等级，0 级起步</summary>
        public int EmotionLevel;

        /// <summary>升了几级但还没领牌。领一张减一</summary>
        public int PendingEmotionCards;

        /// <summary>升到第 n 级需要的情感总值。数组长度就是等级上限</summary>
        public static readonly int[] EmotionThresholds = { 3, 7, 12, 18, 25 };

        public int EmotionTotal => PositiveEmotion + NegativeEmotion;

        public int MaxEmotionLevel => EmotionThresholds.Length;

        /// <summary>按总情感算现在该是几级</summary>
        public static int LevelForEmotion(int total)
        {
            int level = 0;
            for (int i = 0; i < EmotionThresholds.Length; i++)
                if (total >= EmotionThresholds[i]) level = i + 1;

            return level;
        }

        /// <summary>涨情感，返回这次升了几级</summary>
        public int GainEmotion(int positive, int negative)
        {
            if (positive > 0) PositiveEmotion += positive;
            if (negative > 0) NegativeEmotion += negative;
            if (positive <= 0 && negative <= 0) return 0;

            int want = LevelForEmotion(EmotionTotal);
            int gained = want - EmotionLevel;
            if (gained <= 0) return 0;

            EmotionLevel = want;
            PendingEmotionCards += gained;
            return gained;
        }

        public override string ToString() => $"{Def.Name}#{Id}";
    }
}
