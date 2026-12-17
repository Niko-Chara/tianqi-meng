using Tianqi.Core.Grid;

namespace Tianqi.Core.Battle
{
    /// <summary>
    /// 格子伤害标签。一次攻击里不同格子可以有不同的标签，由角色或牌写明，不按距离自动衰减。
    /// </summary>
    public enum DamageTag
    {
        /// <summary>黑：常规伤害</summary>
        Black = 0,

        /// <summary>灰：伤害减半，向下取整；不参与拼刀/精准，只参与闪避（后面做）</summary>
        Gray = 1,

        /// <summary>红：常规伤害，贴 Z 轴；不可格挡、不可拼刀</summary>
        Red = 2
    }

    /// <summary>给某个格子单独指定伤害标签。偏移以攻击源为原点，朝向为上</summary>
    public struct CellDamageTag
    {
        public GridPos Offset;
        public DamageTag Tag;

        public CellDamageTag(GridPos offset, DamageTag tag)
        {
            Offset = offset;
            Tag = tag;
        }

        public CellDamageTag(int x, int y, DamageTag tag)
            : this(new GridPos(x, y), tag)
        {
        }
    }
}
