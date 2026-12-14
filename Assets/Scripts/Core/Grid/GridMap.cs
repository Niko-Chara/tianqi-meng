namespace Tianqi.Core.Grid
{
    /// <summary>地图地形。只负责格子的通行性，单位占位由对局状态管</summary>
    public sealed class GridMap
    {
        private readonly bool[] _blocked;

        public int Width { get; }

        public int Height { get; }

        public GridMap(int width, int height)
        {
            Width = width;
            Height = height;
            _blocked = new bool[width * height];
        }

        /// <summary>默认 7×7 空场</summary>
        public static GridMap CreateDefault() => new GridMap(7, 7);

        public bool InBounds(GridPos p) => p.X >= 0 && p.X < Width && p.Y >= 0 && p.Y < Height;

        private int Index(GridPos p) => p.Y * Width + p.X;

        public bool IsBlocked(GridPos p) => InBounds(p) && _blocked[Index(p)];

        public void SetBlocked(GridPos p, bool value)
        {
            if (InBounds(p)) _blocked[Index(p)] = value;
        }

        /// <summary>地形可走</summary>
        public bool IsWalkable(GridPos p) => InBounds(p) && !_blocked[Index(p)];
    }
}
