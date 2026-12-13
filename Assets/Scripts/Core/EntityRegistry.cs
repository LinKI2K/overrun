using System.Collections.Generic;

namespace Overrun
{
    /// <summary>
    /// 实体注册表：敌人进出场景时自注册/注销，索敌直接遍历这张表。
    /// 替代 FindObjectsOfType —— 后者每次调用都返回新数组并全场景扫描，是 L0 的主要 GC 来源。
    /// 删除用尾元素补位（O(1)），所以每个实体必须记住自己的下标。
    /// </summary>
    public static class EntityRegistry
    {
        public static readonly List<Enemy> Enemies = new List<Enemy>(4096);

        static int _sliceCounter;

        public static int NextSlice(int buckets)
        {
            int slice = _sliceCounter % buckets;
            _sliceCounter++;
            return slice;
        }

        public static void Register(Enemy e)
        {
            e.RegistryIndex = Enemies.Count;
            Enemies.Add(e);
        }

        public static void Unregister(Enemy e)
        {
            int i = e.RegistryIndex;
            if (i < 0 || i >= Enemies.Count || Enemies[i] != e) return;

            int last = Enemies.Count - 1;
            Enemies[i] = Enemies[last];
            Enemies[i].RegistryIndex = i;
            Enemies.RemoveAt(last);
        }

        public static void Clear()
        {
            Enemies.Clear();
            _sliceCounter = 0;
        }
    }
}
