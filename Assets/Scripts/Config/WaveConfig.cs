using UnityEngine;

namespace Overrun
{
    [CreateAssetMenu(menuName = "Overrun/Wave Config", fileName = "WaveConfig")]
    public class WaveConfig : ScriptableObject
    {
        public string id = "wave_default";
        public float baseInterval = 0.55f;
        public float minInterval = 0.08f;
        public float spawnRadius = 11f;

        [Tooltip("每过多少秒，单次出怪数量 +1")]
        public float batchStepSeconds = 25f;

        [Tooltip("每过 1 秒，出怪间隔缩短多少")]
        public float intervalDecayPerSecond = 0.008f;
    }
}
