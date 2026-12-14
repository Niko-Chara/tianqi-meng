namespace Tianqi.Core.Battle
{
    /// <summary>
    /// 行动轮内的生效优先级。数值越小越先结算。
    /// 实现上按这个顺序遍历，以后要插新档位只改这里和 AddPriority 表。
    /// </summary>
    public enum ActionPriority
    {
        /// <summary>暗器触发后的攻击，穿透格挡</summary>
        TriggeredAttack = 0,
        Block = 1,
        Move = 2,
        Place = 3,
        Attack = 4
    }
}
