using System.Collections.Generic;
using Tianqi.Core.Battle;

namespace Tianqi.Core.Grid
{
    /// <summary>攻击形状结算。只管「覆盖哪些格」和「每格的方向标签」</summary>
    public static class AttackResolver
    {
        /// <summary>从源头指向目标格的位移，拆成基方向标签</summary>
        public static DirTag TagsFromOrigin(GridPos origin, GridPos target)
        {
            DirTag tags = DirTag.None;
            if (target.X > origin.X) tags |= DirTag.Right;
            else if (target.X < origin.X) tags |= DirTag.Left;
            if (target.Y > origin.Y) tags |= DirTag.Down;
            else if (target.Y < origin.Y) tags |= DirTag.Up;
            return tags;
        }

        /// <summary>
        /// 取攻击在某一格的伤害标签。
        /// 只有角色或牌写死的标签，没有自动衰减；投掷物默认按红算。
        /// </summary>
        public static DamageTag DamageTagAt(AttackProfile profile, GridPos origin, Facing facing, GridPos cell)
        {
            if (profile == null) return DamageTag.Black;

            // 投掷物没单独写标签时自带红；写了就按写的来
            DamageTag tag = profile.DefaultDamageTag;
            if (profile.Kind == AttackKind.Thrown && tag == DamageTag.Black) tag = DamageTag.Red;

            if (profile.CellDamageTags == null) return tag;

            int quarter = QuarterFromFacing(facing);
            for (int i = 0; i < profile.CellDamageTags.Length; i++)
            {
                var entry = profile.CellDamageTags[i];
                var rotated = RotateQuarter(entry.Offset, quarter);
                if (origin.Offset(rotated.X, rotated.Y) == cell) return entry.Tag;
            }

            return tag;
        }

        /// <summary>把形状铺成实际格子。出界的格直接丢弃</summary>
        public static List<GridPos> ResolveShape(GridPos origin, Facing facing, AttackProfile profile, GridMap map)
        {
            var cells = new List<GridPos>();
            if (profile == null) return cells;

            switch (profile.Shape)
            {
                case ShapeKind.Forward:
                {
                    Directions.ToOffset(facing, out int dx, out int dy);
                    // 从攻击源自己脚下开始算，包含源头那一格
                    for (int i = 0; i <= profile.Distance; i++)
                    {
                        var pos = origin.Offset(dx * i, dy * i);
                        if (!map.InBounds(pos)) break;
                        cells.Add(pos);
                    }
                    break;
                }

                case ShapeKind.Around:
                {
                    // 含中心格。踩在上面的人要能被打到，排除自己交给命中环节做
                    int r = profile.Distance;
                    for (int oy = -r; oy <= r; oy++)
                    {
                        for (int ox = -r; ox <= r; ox++)
                        {
                            var pos = origin.Offset(ox, oy);
                            if (map.InBounds(pos) && !map.IsBlocked(pos)) cells.Add(pos);
                        }
                    }
                    break;
                }

                case ShapeKind.Custom:
                {
                    if (profile.Pattern == null) break;
                    // 自定义坐标表以「朝向为上」定义，按朝向旋转。
                    // 斜向朝向的旋转后续再补，先只支持正交四向
                    int quarter = QuarterFromFacing(facing);
                    foreach (var rel in profile.Pattern)
                    {
                        var rotated = RotateQuarter(rel, quarter);
                        var pos = origin.Offset(rotated.X, rotated.Y);
                        if (map.InBounds(pos) && !map.IsBlocked(pos)) cells.Add(pos);
                    }
                    break;
                }
            }

            return cells;
        }

        /// <summary>朝向换算成顺时针 90° 的倍数</summary>
        private static int QuarterFromFacing(Facing facing)
        {
            switch (facing)
            {
                case Facing.Up: return 0;
                case Facing.Right: return 1;
                case Facing.Down: return 2;
                case Facing.Left: return 3;
                default: return 0;
            }
        }

        /// <summary>绕原点顺时针旋转 90° 的倍数</summary>
        private static GridPos RotateQuarter(GridPos p, int quarter)
        {
            int x = p.X, y = p.Y;
            for (int i = 0; i < quarter; i++)
            {
                int nx = -y;
                int ny = x;
                x = nx;
                y = ny;
            }
            return new GridPos(x, y);
        }
    }
}
