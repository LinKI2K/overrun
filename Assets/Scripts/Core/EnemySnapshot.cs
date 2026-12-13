using System.Collections.Generic;
using UnityEngine;

namespace Overrun
{
    /// <summary>
    /// 每帧一次的位置快照。分离力要读大量邻居位置，
    /// 直接反复访问 Transform.position 是原生调用，会盖掉算法本身的开销。
    /// L2a/L2b 共用这份快照，保证两边只差「查找结构」这一个变量。
    /// </summary>
    public static class EnemySnapshot
    {
        public static Vector2[] Positions = new Vector2[4096];
        public static int Count;

        public static void Rebuild(List<Enemy> enemies)
        {
            if (Positions.Length < enemies.Count) Positions = new Vector2[enemies.Count * 2];

            Count = enemies.Count;
            for (int i = 0; i < Count; i++)
                Positions[i] = enemies[i].transform.position;
        }
    }
}
