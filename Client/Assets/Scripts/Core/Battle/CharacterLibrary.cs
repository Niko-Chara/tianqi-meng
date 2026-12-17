using Tianqi.Core.Cards;
using Tianqi.Core.Grid;

namespace Tianqi.Core.Battle
{
    /// <summary>
    /// 角色与技能数据。先放代码里，等角色多了再考虑外部配置。
    /// </summary>
    public static class CharacterLibrary
    {
        public static CharacterDef[] All() => new[] { Warrior(), Archer() };

        // ------------------------------------------------------------ 战士

        public static CharacterDef Warrior()
            => new CharacterDef
            {
                Id = "warrior",
                Name = "战士",
                BaseStats = new Stats(4, 3, 3, 0),
                MoveDistance = 2,
                BasicAttack = new AttackProfile
                {
                    Kind = AttackKind.Melee,
                    Shape = ShapeKind.Forward,
                    Distance = 2,
                    Hit = HitPolicy.First
                },
                SkillPool = WarriorSkills(),
                EmotionPool = WarriorDreamPool()
            };

        public static CardDef[] WarriorSkills()
            => new[]
            {
                // 1. 前 3 格，伤害+2
                new CardDef
                {
                    Id = "w_cleave",
                    Name = "重斩",
                    Kind = CardKind.Skill,
                    SpeedCost = 2,
                    SlotPatterns = new[] { SlotMask.S2, SlotMask.S4 },
                    UsesFacing = true,
                    Cooldown = 4,
                    DamageBonus = 2,
                    OwnAttack = new AttackProfile
                    {
                        Kind = AttackKind.Melee,
                        Shape = ShapeKind.Forward,
                        Distance = 3,
                        Hit = HitPolicy.First
                    }
                },

                // 2. 3×3 范围，不写攻击方向
                new CardDef
                {
                    Id = "w_sweep",
                    Name = "横扫",
                    Kind = CardKind.Skill,
                    SpeedCost = 2,
                    SlotPatterns = new[] { SlotMask.S2, SlotMask.S4 },
                    UsesFacing = false,
                    Cooldown = 4,
                    OwnAttack = new AttackProfile
                    {
                        Kind = AttackKind.Melee,
                        Shape = ShapeKind.Around,
                        Distance = 1,
                        Hit = HitPolicy.All,
                        RequiresFacing = false
                    }
                },

                // 3. 本小回合攻击+2，攻击后冲到最远格
                new CardDef
                {
                    Id = "w_charge",
                    Name = "突进",
                    Kind = CardKind.Skill,
                    SpeedCost = 2,
                    SlotPatterns = new[] { SlotMask.S3 },
                    UsesFacing = false,
                    Cooldown = 4,
                    ChargesOnAttack = true,
                    SelfStatus = new StatusDef
                    {
                        Id = "w_rage",
                        Name = "战意",
                        Kind = StatusKind.Buff,
                        Duration = 1,
                        Mod = new StatMod { Attack = 2, DamageTakenPercent = 100 }
                    }
                }
            };

        // ------------------------------------------------------------ 射手

        public static CharacterDef Archer()
            => new CharacterDef
            {
                Id = "archer",
                Name = "射手",
                BaseStats = new Stats(2, 3, 4, 0),
                MoveDistance = 1,
                BasicAttack = new AttackProfile
                {
                    Kind = AttackKind.SmallProjectile,
                    Shape = ShapeKind.Forward,
                    Distance = 3,
                    Hit = HitPolicy.First
                },
                SkillPool = ArcherSkills(),
                EmotionPool = ArcherDreamPool()
            };

        public static CardDef[] ArcherSkills()
            => new[]
            {
                // 1. 五格穿刺
                new CardDef
                {
                    Id = "a_pierce",
                    Name = "穿云箭",
                    Kind = CardKind.Skill,
                    SpeedCost = 2,
                    SlotPatterns = new[] { SlotMask.S2, SlotMask.S4 },
                    UsesFacing = true,
                    Cooldown = 3,
                    DamageBonus = 1,
                    OwnAttack = new AttackProfile
                    {
                        Kind = AttackKind.SmallProjectile,
                        Shape = ShapeKind.Forward,
                        Distance = 5,
                        Hit = HitPolicy.First
                    }
                },

                // 2. 放一个地雷
                new CardDef
                {
                    Id = "a_mine",
                    Name = "绊索",
                    Kind = CardKind.Skill,
                    SpeedCost = 2,
                    SlotPatterns = new[] { SlotMask.S3 },
                    UsesFacing = true,
                    Cooldown = 3,
                    Placable = new PlacableDef
                    {
                        Id = "mine",
                        Name = "绊索",
                        PlaceRange = 2,
                        TriggerRange = 1,
                        ImmediateTrigger = false,
                        MaxTriggers = 1,
                        Attack = new AttackProfile
                        {
                            Kind = AttackKind.Thrown,
                            Shape = ShapeKind.Around,
                            Distance = 1,
                            Hit = HitPolicy.All,
                            RequiresFacing = false,
                            DefaultDamageTag = DamageTag.Red
                        }
                    }
                },

                // 3. 本小回合伤害减半，换来挡不住的近距离
                new CardDef
                {
                    Id = "a_focus",
                    Name = "瞄准",
                    Kind = CardKind.Skill,
                    SpeedCost = 0,
                    SlotPatterns = new[] { SlotMask.S3 },
                    UsesFacing = false,
                    Cooldown = 2,
                    SelfStatus = new StatusDef
                    {
                        Id = "a_focus",
                        Name = "瞄准",
                        Kind = StatusKind.Buff,
                        Duration = 1,
                        Mod = new StatMod { Attack = 3, DamageTakenPercent = 100 }
                    }
                }
            };

        // ------------------------------------------------------------ 测试梦境牌

        /// <summary>
        /// 先给两个角色各一套测试梦境牌：全部 2 速、占 3 号槽、攻击伤害+1。
        /// 每侧门槛 1 的有 3 张，保证第一次三选一就能凑满；另两张门槛 7 / 12 用来验证解锁。
        /// 门槛是「对应那一侧的情感点数」，不是总情感
        /// </summary>
        public static CardDef[] WarriorDreamPool() => DreamPool("w");

        public static CardDef[] ArcherDreamPool() => DreamPool("a");

        private static CardDef[] DreamPool(string prefix)
        {
            return new[]
            {
                TestDream(prefix + "_dream_p1", "美梦·轻语", EmotionTag.Positive, 1),
                TestDream(prefix + "_dream_p2", "美梦·暖阳", EmotionTag.Positive, 1),
                TestDream(prefix + "_dream_p3", "美梦·飞跃", EmotionTag.Positive, 1),
                TestDream(prefix + "_dream_p4", "美梦·凯旋", EmotionTag.Positive, 7),
                TestDream(prefix + "_dream_p5", "美梦·永恒", EmotionTag.Positive, 12),
                TestDream(prefix + "_dream_n1", "噩梦·低语", EmotionTag.Negative, 1),
                TestDream(prefix + "_dream_n2", "噩梦·迷途", EmotionTag.Negative, 1),
                TestDream(prefix + "_dream_n3", "噩梦·坠落", EmotionTag.Negative, 1),
                TestDream(prefix + "_dream_n4", "噩梦·崩塌", EmotionTag.Negative, 7),
                TestDream(prefix + "_dream_n5", "噩梦·深渊", EmotionTag.Negative, 12)
            };
        }

        private static CardDef TestDream(string id, string name, EmotionTag tag, int minEmotion)
            => new CardDef
            {
                Id = id,
                Name = name,
                Kind = CardKind.Attack,
                SpeedCost = 2,
                SlotPatterns = new[] { SlotMask.S3 },
                UsesFacing = true,
                DamageBonus = 1,
                Emotion = tag,
                MinEmotion = minEmotion
            };
    }
}
