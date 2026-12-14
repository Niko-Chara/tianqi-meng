namespace Tianqi.Core.Battle
{
    /// <summary>五种攻击类型</summary>
    public enum AttackKind
    {
        Melee = 0,
        SmallProjectile = 1,
        LargeProjectile = 2,
        Thrown = 3,
        Spell = 4
    }

    /// <summary>伤害属性。精神伤害等量扣 san</summary>
    public enum DamageNature
    {
        Normal = 0,
        Mental = 1
    }

    /// <summary>命中策略。射手直线只打最近一个，范围攻击打满</summary>
    public enum HitPolicy
    {
        First = 0,
        All = 1
    }
}
