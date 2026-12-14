namespace Tianqi.Core.Cards
{
    /// <summary>
    /// 情感牌归属哪一侧。
    /// 正面牌从「打中人、格挡成功」一路涨起来，负面牌从「被打、落空、被化解」攒出来。
    /// Neutral 的牌不进情感池，只有角色自己的专属牌才标 Positive / Negative。
    /// </summary>
    public enum EmotionTag
    {
        Neutral = 0,
        Positive = 1,
        Negative = 2
    }
}
