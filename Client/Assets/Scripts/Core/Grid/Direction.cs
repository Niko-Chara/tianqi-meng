using System;

namespace Tianqi.Core.Grid
{
    /// <summary>八向朝向。Y 轴向下，与屏幕坐标系一致</summary>
    public enum Facing
    {
        Up = 0,
        UpRight = 1,
        Right = 2,
        DownRight = 3,
        Down = 4,
        DownLeft = 5,
        Left = 6,
        UpLeft = 7
    }

    /// <summary>
    /// 方向基标签。只有上下左右四个基向量，斜向由两位组合。
    /// 红色攻击贴 Up（Z 轴），格挡标签里没有 Z，所以天然挡不住。
    /// </summary>
    [Flags]
    public enum DirTag
    {
        None = 0,
        Up = 1 << 0,
        Down = 1 << 1,
        Left = 1 << 2,
        Right = 1 << 3,

        /// <summary>Z 轴，从头顶落下。格挡只有平面四向，所以天然对不上</summary>
        Over = 1 << 4
    }

    public static class Directions
    {
        private static readonly DirTag[] FacingTags =
        {
            DirTag.Up,                    // Up
            DirTag.Up | DirTag.Right,     // UpRight
            DirTag.Right,                 // Right
            DirTag.Down | DirTag.Right,   // DownRight
            DirTag.Down,                  // Down
            DirTag.Down | DirTag.Left,    // DownLeft
            DirTag.Left,                  // Left
            DirTag.Up | DirTag.Left       // UpLeft
        };

        private static readonly int[] Dx = { 0, 1, 1, 1, 0, -1, -1, -1 };
        private static readonly int[] Dy = { -1, -1, 0, 1, 1, 1, 0, -1 };

        /// <summary>朝向拆成基标签，斜向给两位</summary>
        public static DirTag ToTags(Facing facing) => FacingTags[(int)facing & 7];

        /// <summary>朝向对应的单格位移</summary>
        public static void ToOffset(Facing facing, out int dx, out int dy)
        {
            int i = (int)facing & 7;
            dx = Dx[i];
            dy = Dy[i];
        }

        /// <summary>由位移反推朝向，非八向之一返回 false</summary>
        public static bool TryFromOffset(int dx, int dy, out Facing facing)
        {
            int sx = Math.Sign(dx);
            int sy = Math.Sign(dy);
            for (int i = 0; i < 8; i++)
            {
                if (Dx[i] == sx && Dy[i] == sy)
                {
                    facing = (Facing)i;
                    return true;
                }
            }
            facing = Facing.Up;
            return false;
        }

        /// <summary>单个基标签取反</summary>
        public static DirTag Opposite(DirTag single)
        {
            if (single == DirTag.Up) return DirTag.Down;
            if (single == DirTag.Down) return DirTag.Up;
            if (single == DirTag.Left) return DirTag.Right;
            if (single == DirTag.Right) return DirTag.Left;
            return DirTag.None;
        }

        /// <summary>集合整体取反</summary>
        public static DirTag OppositeUnion(DirTag tags)
        {
            DirTag result = DirTag.None;
            if ((tags & DirTag.Up) != 0) result |= DirTag.Down;
            if ((tags & DirTag.Down) != 0) result |= DirTag.Up;
            if ((tags & DirTag.Left) != 0) result |= DirTag.Right;
            if ((tags & DirTag.Right) != 0) result |= DirTag.Left;
            return result;
        }

        /// <summary>
        /// 格挡判定：攻击格标签集合 T，格挡朝向 F。
        /// 存在 t ∈ T 使 opposite(t) ∈ F，则挡得住。
        /// </summary>
        public static bool CanBlock(DirTag attackTags, Facing blockFacing)
            => (OppositeUnion(attackTags) & ToTags(blockFacing)) != 0;

        /// <summary>是否为正交四向</summary>
        public static bool IsOrthogonal(Facing facing)
            => (FacingTags[(int)facing & 7] & (FacingTags[(int)facing & 7] - 1)) == 0;

        /// <summary>
        /// 把任意位移吸附到四个正方向之一。
        /// 取偏移更大的那个轴；正斜角时优先沿用当前朝向那一轴，免得预览乱跳
        /// </summary>
        public static Facing SnapToOrthogonal(int dx, int dy, Facing current)
        {
            if (dx == 0 && dy == 0) return current;

            bool horizontal = Math.Abs(dx) >= Math.Abs(dy);

            if (Math.Abs(dx) == Math.Abs(dy))
            {
                if (current == Facing.Left || current == Facing.Right) horizontal = true;
                else if (current == Facing.Up || current == Facing.Down) horizontal = false;
            }

            if (horizontal) return dx > 0 ? Facing.Right : Facing.Left;
            return dy > 0 ? Facing.Down : Facing.Up;
        }
    }
}
