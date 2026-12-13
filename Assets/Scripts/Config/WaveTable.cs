using UnityEngine;

namespace Overrun
{
    /// <summary>
    /// 波次表：一局由若干波次顺序组成。加波次 = 在这个资产里追加一行。
    /// </summary>
    [CreateAssetMenu(menuName = "Overrun/Wave Table", fileName = "WaveTable")]
    public class WaveTable : ScriptableObject
    {
        public WaveDefinition[] waves = new WaveDefinition[0];

        public int Count
        {
            get { return waves != null ? waves.Length : 0; }
        }

        /// <summary>下标从 0 开始；越界返回 null。</summary>
        public WaveDefinition Get(int index)
        {
            if (waves == null || index < 0 || index >= waves.Length) return null;
            return waves[index];
        }
    }
}
