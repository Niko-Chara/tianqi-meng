using System;
using System.Collections.Generic;
using Tianqi.Core.Cards;

namespace Tianqi.Core.Battle
{
    /// <summary>
    /// 情感牌的抽取。
    /// 按当前正负情感的比例决定抽几张正面、几张负面，再从各自池子里挑门槛够的。
    /// 不用随机：筛选和排序都是确定的，回放能复现
    /// </summary>
    public static class EmotionDeck
    {
        public const int DefaultOfferSize = 3;

        /// <summary>给这个角色凑一份候选牌</summary>
        public static List<CardDef> BuildOffer(Combatant c, int count = DefaultOfferSize)
        {
            var offer = new List<CardDef>();
            if (c == null || c.Def == null || count <= 0) return offer;

            var positive = Candidates(c, EmotionTag.Positive);
            var negative = Candidates(c, EmotionTag.Negative);

            // 正负比例决定两边各抽几张
            int total = c.EmotionTotal;
            int posWanted = total <= 0 ? 0 : (int)Math.Round((double)count * c.PositiveEmotion / total);

            int posTake = Math.Min(positive.Count, posWanted);
            int negTake = Math.Min(negative.Count, count - posTake);

            // 一边不够就从另一边补
            posTake = Math.Min(positive.Count, count - negTake);
            negTake = Math.Min(negative.Count, count - posTake);

            for (int i = 0; i < posTake; i++) offer.Add(positive[i]);
            for (int i = 0; i < negTake; i++) offer.Add(negative[i]);

            return offer;
        }

        /// <summary>门槛够得着的牌，强的先出：门槛高的排前面</summary>
        private static List<CardDef> Candidates(Combatant c, EmotionTag tag)
        {
            int have = tag == EmotionTag.Positive ? c.PositiveEmotion : c.NegativeEmotion;
            var list = new List<CardDef>();

            // 这一侧一点情感都没有，就不该出这一侧的牌
            if (have <= 0) return list;

            var pool = c.Def.EmotionPool;
            if (pool == null) return list;

            for (int i = 0; i < pool.Length; i++)
            {
                var card = pool[i];
                if (card == null) continue;
                if (card.Emotion != tag) continue;
                if (card.MinEmotion > have) continue;
                list.Add(card);
            }

            // 确定的排序：门槛高的在前，同门槛按 Id
            list.Sort((a, b) =>
            {
                int byNeed = b.MinEmotion.CompareTo(a.MinEmotion);
                return byNeed != 0 ? byNeed : string.CompareOrdinal(a.Id, b.Id);
            });

            return list;
        }
    }
}
