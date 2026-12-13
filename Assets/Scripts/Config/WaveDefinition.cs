using UnityEngine;

namespace Overrun
{
    /// <summary>
    /// 单个波次的定义。加新波次只需在 WaveTable 里追加一条，不改代码。
    /// </summary>
    [System.Serializable]
    public class WaveDefinition
    {
        [Tooltip("波次序号，从 1 开始")]
        public int waveIndex = 1;

        [Tooltip("本波时长（秒）")]
        public float duration = 30f;

        [Tooltip("本波评级用的目标击杀数，达到即该项满分")]
        public int targetKills = 40;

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
    }
}
