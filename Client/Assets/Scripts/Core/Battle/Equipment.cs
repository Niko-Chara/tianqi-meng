namespace Tianqi.Core.Battle
{
    /// <summary>装备槽四色</summary>
    public enum SlotColor
    {
        /// <summary>角色专属，可做角色特化玩法</summary>
        Black = 0,
        /// <summary>全角色通用</summary>
        Gray = 1,
        /// <summary>消耗牌槽，装一张消耗牌</summary>
        Red = 2,
        /// <summary>万能槽</summary>
        Blue = 3
    }

    /// <summary>装备定义。效果先按面板修正做，更复杂的等具体装备出来再扩</summary>
    public sealed class EquipmentDef
    {
        public string Id;
        public string Name;
        public SlotColor Color;

        /// <summary>装备提供的面板修正</summary>
        public StatMod Mod = StatMod.None;

        public override string ToString() => Name;
    }
}
