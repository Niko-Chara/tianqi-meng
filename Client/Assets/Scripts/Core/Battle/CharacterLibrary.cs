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
                SkillPool = WarriorSkills()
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
                SkillPool = ArcherSkills()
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
    }
}
