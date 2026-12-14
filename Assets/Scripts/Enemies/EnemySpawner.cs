using System.Collections.Generic;
using UnityEngine;

namespace Overrun
{
    /// <summary>
    /// 波次刷怪 + 敌人对象池。
    /// L1 改动：敌人不再每次 Instantiate/Destroy，而是从池里取、用完归还，
    /// 出池时统一 ResetState（位置、血量、时间片、目标）。
    /// 池子按需增长，但复用之后不再产生实例化开销。
    /// </summary>
    public class EnemySpawner : MonoBehaviour
    {
        public static EnemySpawner Current;

        [Header("预制体与挂点")]
        [SerializeField] GameObject enemyPrefab;
        [SerializeField] Transform spawnRoot;

        [Header("配置")]
        [SerializeField] WaveConfig config;

        [Header("波次参数（运行期工作副本，初始值来自配置）")]
        [SerializeField] float baseInterval = 0.55f;
        [SerializeField] float minInterval = 0.08f;
        [SerializeField] float spawnRadius = 11f;

        [SerializeField] float batchStepSeconds = 25f;
        [SerializeField] float intervalDecayPerSecond = 0.008f;

        readonly Stack<Enemy> _free = new Stack<Enemy>(1024);
        float _timer;
        bool _stopped;

        public float SpawnRadius
        {
            get { return spawnRadius; }
            set { spawnRadius = value; }
        }

        void Awake()
        {
            Current = this;
            ApplyConfig();
        }

        /// <summary>把配置写进运行期字段，之后词条/难度只改字段不动资产。</summary>
        public void ApplyConfig()
        {
            if (config == null) return;
            baseInterval = config.baseInterval;
            minInterval = config.minInterval;
            spawnRadius = config.spawnRadius;
            batchStepSeconds = config.batchStepSeconds;
            intervalDecayPerSecond = config.intervalDecayPerSecond;
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        void Update()
        {
            if (_stopped) return;
            if (GameManager.I != null && GameManager.I.IsOver) return;

            _timer -= Time.deltaTime;
            if (_timer > 0f) return;

            float elapsed = GameManager.I != null ? GameManager.I.Elapsed : 0f;
            _timer = Mathf.Max(minInterval, baseInterval - elapsed * intervalDecayPerSecond);

            int batch = 1 + Mathf.FloorToInt(elapsed / batchStepSeconds);
            for (int i = 0; i < batch; i++) SpawnOne();
        }

        public void StopSpawning()
        {
            _stopped = true;
        }

        /// <summary>按波次定义覆盖出怪节奏（波次表里加一行即可换难度曲线）。</summary>
        public void ApplyWave(WaveDefinition wave)
        {
            if (wave == null) return;
            baseInterval = wave.baseInterval;
            minInterval = wave.minInterval;
            spawnRadius = wave.spawnRadius;
            batchStepSeconds = wave.batchStepSeconds;
            intervalDecayPerSecond = wave.intervalDecayPerSecond;
        }

        public void RestartSpawn()
        {
            _stopped = false;
            _timer = 0f;
        }

        public void SpawnOne()
        {
            Vector2 dir = Random.insideUnitCircle.normalized;
            if (dir.sqrMagnitude < 0.01f) dir = Vector2.right;

            var pos = new Vector3(dir.x * spawnRadius * 1.7f, dir.y * spawnRadius, 0f);
            SpawnAt(pos);
        }

        public void SpawnAt(Vector3 pos)
        {
            Get(pos);
        }

        Enemy Get(Vector3 pos)
        {
            Enemy enemy = _free.Count > 0 ? _free.Pop() : Create();
            if (enemy == null) return null;

            enemy.transform.SetParent(spawnRoot != null ? spawnRoot : transform, false);
            enemy.gameObject.SetActive(true);
            enemy.ResetState(pos, EntityRegistry.NextSlice(EnemyUpdater.Buckets));
            return enemy;
        }

        public void Release(Enemy enemy)
        {
            if (enemy == null) return;
            if (!enemy.gameObject.activeSelf) return; // 防止重复归还
            enemy.gameObject.SetActive(false);
            _free.Push(enemy);
        }

        /// <summary>清场：把场上所有敌人归还池子。</summary>
        public void ReleaseAll()
        {
            var list = EntityRegistry.Enemies;
            for (int i = list.Count - 1; i >= 0; i--) Release(list[i]);
        }

        Enemy Create()
        {
            if (enemyPrefab == null)
            {
                Debug.LogError("[Overrun] EnemySpawner 的 enemyPrefab 没有赋值");
                return null;
            }

            var go = Instantiate(enemyPrefab, spawnRoot != null ? spawnRoot : transform);
            return go.GetComponent<Enemy>();
        }
    }
}
