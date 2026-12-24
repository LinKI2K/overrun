using UnityEngine;

namespace Overrun
{
    /// <summary>
    /// 单波中一类敌人的固定配额。
    /// config 决定数值，prefab 决定表现（prefab 上的 Enemy 应引用同一个 config）。
    /// </summary>
    [System.Serializable]
    public class WaveEntry
    {
        public EnemyConfig config;
        public GameObject prefab;
        public int count = 10;
    }

    /// <summary>
    /// 单个波次的定义。加新波次只需在 WaveTable 里追加一条，不改代码。
    /// 出怪从「按时间无限刷」改为「按 entries 固定配额」，配额出完且场上清空即结束。
    /// </summary>
    [System.Serializable]
    public class WaveDefinition
    {
        [Tooltip("波次序号，从 1 开始")]
        public int waveIndex = 1;

        [Tooltip("本波时长上限（秒），到时强制结算，防止卡住")]
        public float duration = 30f;

        [Tooltip("本波敌人类型与固定配额；评级分母由配额自动求和")]
        public WaveEntry[] entries = new WaveEntry[0];

        [Header("结束条件")]
        [Tooltip("配额出完且场上清空后提前结束本波")]
        public bool endWhenArenaEmpty = true;

        [Tooltip("清场后延迟多少秒结算，避免切场瞬间子弹/特效被截断")]
        public float emptyGrace = 0.6f;

        [Header("出怪节奏")]
        public float baseInterval = 0.55f;
        public float minInterval = 0.08f;
        public float spawnRadius = 11f;

        [Tooltip("每过多少秒，单次出怪数量 +1")]
        public float batchStepSeconds = 25f;

        [Tooltip("每过 1 秒，出怪间隔缩短多少")]
        public float intervalDecayPerSecond = 0.008f;

        [Header("难度")]
        [Tooltip("敌人血量倍率，随波次递增")]
        public float enemyHpMul = 1f;

        [Tooltip("敌人移速倍率")]
        public float enemySpeedMul = 1f;

        /// <summary>本波出怪总配额，评级分母；避免与手填 targetKills 两处维护。</summary>
        public int TotalQuota
        {
            get
            {
                int sum = 0;
                if (entries != null)
                {
                    for (int i = 0; i < entries.Length; i++)
                        if (entries[i] != null && entries[i].count > 0)
                            sum += entries[i].count;
                }
                return sum;
            }
        }
    }
}
