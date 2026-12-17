using System;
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

        /// <summary>一区手牌上限</summary>
        public const int HandCapacity = 10;

        /// <summary>一区手牌。最左边几个位置固定留给基础牌，其余位置才能放别的牌</summary>
        public readonly List<CardDef> Hand = new List<CardDef>();

        /// <summary>二区：一区放不下的牌和梦境牌溢出到这里，界面按页翻看，也能像一区一样选中出牌</summary>
        public readonly List<CardDef> SecondZone = new List<CardDef>();

        /// <summary>一区最左边留给基础牌的位置数：攻击×2、格挡、稍息、移动若干</summary>
        public int ReservedBasicSlots => CardLibrary.BasicHandSize(Def != null ? Def.MoveCards : 0);

        /// <summary>一区里除基础牌保留位之外，还能放几张别的牌</summary>
        public int NonBasicSlots => HandCapacity > ReservedBasicSlots ? HandCapacity - ReservedBasicSlots : 0;

        /// <summary>一区当前有几张非基础牌</summary>
        public int NonBasicInHandCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Hand.Count; i++)
                    if (!Hand[i].IsBasic) n++;
                return n;
            }
        }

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

        /// <summary>一区+二区合计最多几张消耗牌</summary>
        public int MaxConsumablesInHand = 2;

        /// <summary>大回合开始：重置速度池与消耗牌。上一大回合没用掉的消耗牌不跨回合带走</summary>
        public void OnBigRoundStart()
        {
            Hand.RemoveAll(c => c.Kind == CardKind.Consumable);
            SecondZone.RemoveAll(c => c.Kind == CardKind.Consumable);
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
            // 一区的非基础牌留下；基础牌每小回合重新补在最左边
            var carry = new List<CardDef>();
            for (int i = 0; i < Hand.Count; i++)
                if (!Hand[i].IsBasic) carry.Add(Hand[i]);

            // 基础牌只认一区最左边的保留位，不该出现在二区
            SecondZone.RemoveAll(c => c.IsBasic);

            Hand.Clear();
            var basics = CardLibrary.BasicHand(Def != null ? Def.MoveCards : 0);
            for (int i = 0; i < basics.Length && Hand.Count < HandCapacity; i++)
                Hand.Add(basics[i]);

            for (int i = 0; i < carry.Count; i++) AddToHandOrSecond(carry[i]);

            // 技能：已经在一区或二区的不重复加；不在的才按冷却返回
            for (int i = 0; i < Skills.Count; i++)
            {
                var skill = Skills[i];
                if (skill == null) continue;
                if (Hand.Contains(skill) || SecondZone.Contains(skill)) continue;

                Cooldowns.TryGetValue(skill.Id, out int cd);
                if (cd <= 0) AddToHandOrSecond(skill);
                else Cooldowns[skill.Id] = cd - 1;
            }

            // 消耗牌：本大回合余量和一区+二区总数一起限制
            if (ConsumableCard != null)
            {
                int held = CountHeld(CardKind.Consumable);
                int target = Math.Min(ConsumableLeft, MaxConsumablesInHand);
                for (int i = held; i < target; i++) AddToHandOrSecond(ConsumableCard);
            }

            // 固定牌补完以后，一区还有空位就从二区补进来
            while (SecondZone.Count > 0 && Hand.Count < HandCapacity && NonBasicInHandCount < NonBasicSlots)
            {
                var card = SecondZone[0];
                SecondZone.RemoveAt(0);
                Hand.Add(card);
            }
        }

        /// <summary>
        /// 获得一张牌。一区还没满、且不是基础牌保留位，就进一区；否则进二区。
        /// 抽到新牌、撤销回手、技能返回都走这里，保证两个区的规则一致
        /// </summary>
        public void AddToHandOrSecond(CardDef card)
        {
            if (card == null) return;

            if (card.IsBasic)
            {
                if (Hand.Count < HandCapacity && CountBasicInHand() < ReservedBasicSlots)
                {
                    Hand.Add(card);
                    OrderBasicsToFront();
                }
                else
                {
                    SecondZone.Add(card);
                }
                return;
            }

            if (Hand.Count < HandCapacity && NonBasicInHandCount < NonBasicSlots)
                Hand.Add(card);
            else
                SecondZone.Add(card);
        }

        /// <summary>一区里基础牌的数量</summary>
        public int CountBasicInHand()
        {
            int n = 0;
            for (int i = 0; i < Hand.Count; i++)
                if (Hand[i].IsBasic) n++;
            return n;
        }

        /// <summary>把两个区里某一类的牌数出来</summary>
        private int CountHeld(CardKind kind)
        {
            int n = 0;
            for (int i = 0; i < Hand.Count; i++)
                if (Hand[i].Kind == kind) n++;
            for (int i = 0; i < SecondZone.Count; i++)
                if (SecondZone[i].Kind == kind) n++;
            return n;
        }

        /// <summary>基础牌固定排在一区最左边：攻击 → 格挡 → 稍息 → 移动</summary>
        private void OrderBasicsToFront()
        {
            var basics = new List<CardDef>();
            for (int i = Hand.Count - 1; i >= 0; i--)
            {
                if (!Hand[i].IsBasic) continue;
                basics.Add(Hand[i]);
                Hand.RemoveAt(i);
            }

            basics.Sort((a, b) =>
            {
                int ra = BasicRank(a);
                int rb = BasicRank(b);
                return ra != rb ? ra.CompareTo(rb) : string.CompareOrdinal(a.Id, b.Id);
            });

            Hand.InsertRange(0, basics);
        }

        private static int BasicRank(CardDef card)
        {
            switch (card.Kind)
            {
                case CardKind.Attack: return 0;
                case CardKind.Block: return 1;
                case CardKind.Rest: return 2;
                case CardKind.Move: return 3;
                default: return 4;
            }
        }

        /// <summary>打出后进冷却</summary>
        public void PutOnCooldown(CardDef card)
        {
            if (card.Cooldown > 0) Cooldowns[card.Id] = card.Cooldown;
        }

        public bool TakeFromHand(CardDef card) => TakeFromZone(card, false);

        /// <summary>从一区或二区拿走一张牌。两边都能出牌，只是来源区要记住，撤销时退回去</summary>
        public bool TakeFromZone(CardDef card, bool fromSecondZone)
        {
            var zone = fromSecondZone ? SecondZone : Hand;
            if (card == null || !zone.Remove(card)) return false;
            if (card.Kind == CardKind.Consumable && ConsumableLeft > 0) ConsumableLeft--;
            return true;
        }

        /// <summary>把拿出来的牌放回原来那个区。用于出牌失败或撤销</summary>
        public void PutBackCard(CardDef card, bool fromSecondZone)
        {
            if (card == null) return;
            if (fromSecondZone) SecondZone.Add(card);
            else AddToHandOrSecond(card);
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

        /// <summary>撤销一张已排入的牌：还手牌、退速度、退槽位、清冷却。梦境牌也照常还回来</summary>
        public void RefundCard(CardDef card, SlotMask taken)
        {
            RefundCard(card, taken, false);
        }

        /// <summary>撤销一张从二区打出的牌：退回二区，不能改成塞回一区</summary>
        public void RefundCard(CardDef card, SlotMask taken, bool fromSecondZone)
        {
            if (card == null) return;

            PutBackCard(card, fromSecondZone);

            SpeedLeft += card.SpeedCost;
            if (SpeedLeft > EffectiveSpeed) SpeedLeft = EffectiveSpeed;

            if (taken != SlotMask.None) UsedSlots &= ~taken;

            if (card.Kind == CardKind.Consumable) ConsumableLeft++;
            if (card.Cooldown > 0) Cooldowns[card.Id] = 0;
        }

        public bool CanPaySpeed(int cost) => SpeedLeft >= cost;

        // ------------------------------------------------------------ 情感

        /// <summary>正面情感（美梦）：命中、弹反、拼刀/精准成功等事件会涨</summary>
        public int PositiveEmotion;

        /// <summary>负面情感（噩梦）：被击中、被弹反/格挡、拼刀/精准失败等事件会涨</summary>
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
