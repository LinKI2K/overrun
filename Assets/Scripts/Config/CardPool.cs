using System.Collections.Generic;
using UnityEngine;

namespace Overrun
{
    /// <summary>
    /// 卡池。按品质分档，评级高的波次只能抽到高品质卡。
    /// 加卡 = 新建 CardConfig 资产并拖进来，不改代码。
    /// </summary>
    [CreateAssetMenu(menuName = "Overrun/Card Pool", fileName = "CardPool")]
    public class CardPool : ScriptableObject
    {
        public CardConfig[] cards = new CardConfig[0];

        readonly List<CardConfig> _buffer = new List<CardConfig>(32);

        /// <summary>取某一档的可抽卡列表（引用复用，调用方不要缓存）。</summary>
        public List<CardConfig> OfRarity(CardRarity rarity)
        {
            _buffer.Clear();
            if (cards == null) return _buffer;

            for (int i = 0; i < cards.Length; i++)
                if (cards[i] != null && cards[i].rarity == rarity) _buffer.Add(cards[i]);

            return _buffer;
        }

        /// <summary>抽 n 张不重复的卡，按权重随机。</summary>
        public void Draw(CardRarity rarity, int count, List<CardConfig> result)
        {
            result.Clear();
            var pool = new List<CardConfig>(OfRarity(rarity));
            if (pool.Count == 0) return;

            for (int n = 0; n < count && pool.Count > 0; n++)
            {
                float total = 0f;
                for (int i = 0; i < pool.Count; i++) total += Mathf.Max(0.01f, pool[i].weight);

                float roll = Random.value * total;
                int pick = 0;
                for (int i = 0; i < pool.Count; i++)
                {
                    roll -= Mathf.Max(0.01f, pool[i].weight);
                    if (roll <= 0f) { pick = i; break; }
                }

                result.Add(pool[pick]);
                pool.RemoveAt(pick);
            }
        }
    }
}
