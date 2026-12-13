using UnityEngine;

namespace Overrun
{
    /// <summary>
    /// 时间片调度：把敌人分成 Buckets 组，每帧只跑一组，用累积的 deltaTime 保证运动总量不变。
    /// L0 是每个敌人各自一个 Update，3000 个实体每帧全跑；这里降到 1/4。
    /// </summary>
    public static class EnemyUpdater
    {
        public const int Buckets = 4;

        static readonly float[] Pending = new float[Buckets];

        public static void Tick(float deltaTime)
        {
            int bucket = Time.frameCount % Buckets;
            Pending[bucket] += deltaTime;
            float sliceDelta = Pending[bucket];
            Pending[bucket] = 0f;

            var list = EntityRegistry.Enemies;
            for (int i = 0; i < list.Count; i++)
            {
                var enemy = list[i];
                if (enemy != null && enemy.Slice == bucket) enemy.Tick(sliceDelta);
            }
        }

        public static void ResetSlices()
        {
            for (int i = 0; i < Buckets; i++) Pending[i] = 0f;
        }
    }
}
