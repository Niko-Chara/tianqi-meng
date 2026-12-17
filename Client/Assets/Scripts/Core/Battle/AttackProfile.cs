using Tianqi.Core.Grid;

namespace Tianqi.Core.Battle
{
    /// <summary>攻击形状</summary>
    public enum ShapeKind
    {
        /// <summary>沿朝向的直线，长度 Distance</summary>
        Forward = 0,
        /// <summary>以自身为中心的正方形区域，半径 Distance</summary>
        Around = 1,
        /// <summary>自定义相对坐标表，朝向为上</summary>
        Custom = 2
    }

    /// <summary>
    /// 一次攻击的形状描述。
    /// 覆盖哪些格由 Shape 决定，每格的方向标签由「源头到该格的位移」现算，不依赖坐标表的旋转。
    /// </summary>
    public sealed class AttackProfile
    {
        public AttackKind Kind = AttackKind.Melee;
        public DamageNature Nature = DamageNature.Normal;
        public ShapeKind Shape = ShapeKind.Forward;

        /// <summary>Forward 为长度，Around 为半径</summary>
        public int Distance = 1;

        /// <summary>Custom 用的相对坐标表，朝向为上</summary>
        public GridPos[] Pattern;

        /// <summary>
        /// 没有单独写标签的格子用这个。投掷物不写也按红算
        /// </summary>
        public DamageTag DefaultDamageTag = DamageTag.Black;

        /// <summary>
        /// 单独指定某几格的伤害标签。偏移以攻击源为原点、朝向为上，
        /// 和 Custom 的 Pattern 用同一套坐标；没写的格子用 DefaultDamageTag
        /// </summary>
        public CellDamageTag[] CellDamageTags;

        /// <summary>是否需要朝向。法师那种指定格子的攻击为 false</summary>
        public bool RequiresFacing = true;

        /// <summary>命中策略</summary>
        public HitPolicy Hit = HitPolicy.First;

        public static AttackProfile Melee()
            => new AttackProfile
            {
                Kind = AttackKind.Melee,
                Shape = ShapeKind.Forward,
                Distance = 1,
                Hit = HitPolicy.First
            };

        public static AttackProfile Line(int length)
            => new AttackProfile
            {
                Kind = AttackKind.SmallProjectile,
                Shape = ShapeKind.Forward,
                Distance = length,
                Hit = HitPolicy.First
            };

        public static AttackProfile AroundMe(int radius)
            => new AttackProfile
            {
                Kind = AttackKind.Melee,
                Shape = ShapeKind.Around,
                Distance = radius,
                Hit = HitPolicy.All
            };

        /// <summary>大型飞行物，飞到末端或撞到东西就爆炸</summary>
        public static AttackProfile LargeBall(int length)
            => new AttackProfile
            {
                Kind = AttackKind.LargeProjectile,
                Shape = ShapeKind.Forward,
                Distance = length,
                Hit = HitPolicy.First
            };

        /// <summary>投掷物。从头顶落下，不可格挡、不可拼刀、不参与相撞</summary>
        public static AttackProfile Thrown(int distance)
            => new AttackProfile
            {
                Kind = AttackKind.Thrown,
                Shape = ShapeKind.Forward,
                Distance = distance,
                Hit = HitPolicy.First,
                DefaultDamageTag = DamageTag.Red
            };
    }
}
