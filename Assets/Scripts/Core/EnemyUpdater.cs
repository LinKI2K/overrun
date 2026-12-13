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
            // 每帧只读一次 Transform，供分离力与空间索引共用
            EnemySnapshot.Rebuild(EntityRegistry.Enemies);

            // 网格边长跟分离半径一致，3×3 邻格就能覆盖全部候选
            if (!Mathf.Approximately(SpatialHash.CellSize, Enemy.CurrentSeparationRadius))
                SpatialHash.Configure(new Vector2(-32f, -22f), new Vector2(32f, 22f), Enemy.CurrentSeparationRadius);
            SpatialHash.Build(EnemySnapshot.Positions, EnemySnapshot.Count);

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
