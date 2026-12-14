using System;

namespace Tianqi.Core.Grid
{
    /// <summary>格子坐标。(0,0) 在左上，X 向右，Y 向下</summary>
    public readonly struct GridPos : IEquatable<GridPos>
    {
        public readonly int X;
        public readonly int Y;

        public GridPos(int x, int y)
        {
            X = x;
            Y = y;
        }

        public static readonly GridPos Invalid = new GridPos(int.MinValue, int.MinValue);

        public bool IsValid => X != int.MinValue;

        public GridPos Offset(int dx, int dy) => new GridPos(X + dx, Y + dy);

        public GridPos Step(Facing facing)
        {
            Directions.ToOffset(facing, out int dx, out int dy);
            return new GridPos(X + dx, Y + dy);
        }

        /// <summary>切比雪夫距离，八向棋盘用这个</summary>
        public int ChebyshevDistance(GridPos other)
            => Math.Max(Math.Abs(X - other.X), Math.Abs(Y - other.Y));

        public bool Equals(GridPos other) => X == other.X && Y == other.Y;

        public override bool Equals(object obj) => obj is GridPos other && Equals(other);

        public override int GetHashCode() => (X * 397) ^ Y;

        public static bool operator ==(GridPos a, GridPos b) => a.Equals(b);

        public static bool operator !=(GridPos a, GridPos b) => !a.Equals(b);

        public override string ToString() => $"({X},{Y})";
    }
}
