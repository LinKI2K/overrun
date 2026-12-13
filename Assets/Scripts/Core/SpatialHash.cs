using UnityEngine;

namespace Overrun
{
    /// <summary>
    /// 均匀网格空间索引。格子边长取分离半径，因此只要查 3×3 邻格就能覆盖半径内所有邻居。
    /// 用数组 + 链表（head / next）实现，稳态零分配：
    /// 每帧一次 Array.Fill + 一次插入遍历，查询时只走候选格。
    /// </summary>
    public static class SpatialHash
    {
        public static float CellSize = 0.6f;

        static Vector2 _min;
        static int _cols;
        static int _rows;
        static int[] _head = new int[0];
        static int[] _next = new int[0];

        /// <summary>是否已经按某个格子边长配置过。没配置时列数为 0，索引会越界。</summary>
        public static bool IsConfigured
        {
            get { return _cols > 0 && _rows > 0; }
        }

        public static void Configure(Vector2 min, Vector2 max, float cellSize)
        {
            CellSize = Mathf.Max(0.05f, cellSize);
            _min = min;
            _cols = Mathf.Max(1, Mathf.CeilToInt((max.x - min.x) / CellSize) + 1);
            _rows = Mathf.Max(1, Mathf.CeilToInt((max.y - min.y) / CellSize) + 1);

            int cells = _cols * _rows;
            if (_head.Length < cells) _head = new int[cells];
        }

        public static void Build(Vector2[] positions, int count)
        {
            int cells = _cols * _rows;
            if (_head.Length < cells) _head = new int[cells];
            for (int i = 0; i < cells; i++) _head[i] = -1;

            if (_next.Length < count) _next = new int[Mathf.Max(count, 64)];

            for (int i = 0; i < count; i++)
            {
                int cell = CellIndex(positions[i]);
                _next[i] = _head[cell];
                _head[cell] = i;
            }
        }

        static int CellIndex(Vector2 p)
        {
            int lastX = Mathf.Max(0, _cols - 1);
            int lastY = Mathf.Max(0, _rows - 1);
            int x = Mathf.Clamp((int)((p.x - _min.x) / CellSize), 0, lastX);
            int y = Mathf.Clamp((int)((p.y - _min.y) / CellSize), 0, lastY);
            return y * _cols + x;
        }

        /// <summary>把半径内候选实体的下标写进 buffer，返回个数（写满即截断）。</summary>
        public static int Query(Vector2 center, float radius, int[] buffer)
        {
            if (!IsConfigured) return 0;

            int lastX = Mathf.Max(0, _cols - 1);
            int lastY = Mathf.Max(0, _rows - 1);

            int x0 = Mathf.Clamp((int)((center.x - radius - _min.x) / CellSize), 0, lastX);
            int x1 = Mathf.Clamp((int)((center.x + radius - _min.x) / CellSize), 0, lastX);
            int y0 = Mathf.Clamp((int)((center.y - radius - _min.y) / CellSize), 0, lastY);
            int y1 = Mathf.Clamp((int)((center.y + radius - _min.y) / CellSize), 0, lastY);

            int found = 0;
            int cap = buffer.Length;

            for (int y = y0; y <= y1; y++)
            {
                int rowBase = y * _cols;
                for (int x = x0; x <= x1; x++)
                {
                    for (int i = _head[rowBase + x]; i != -1; i = _next[i])
                    {
                        if (found >= cap) return found;
                        buffer[found++] = i;
                    }
                }
            }
            return found;
        }
    }
}
