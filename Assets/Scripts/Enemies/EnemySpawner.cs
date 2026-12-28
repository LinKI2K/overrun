using System.Collections.Generic;
using UnityEngine;

namespace Overrun
{
    /// <summary>
    /// 波次刷怪 + 敌人对象池。
    /// L1：敌人不再每次 Instantiate/Destroy，而是从池里取、用完归还。
    /// 波次配置化：按 EnemyConfig 分池，出怪从「按时间无限刷」改为「按 entries 固定配额队列」，
    /// 队列出完即停，剩下的交给 WaveDirector 判清场。
    /// 池子按需增长，复用之后不再产生实例化开销。
    /// </summary>
    public class EnemySpawner : MonoBehaviour
    {
        public static EnemySpawner Current;

        [Header("预制体与挂点")]
        [SerializeField] GameObject enemyPrefab;   // 默认基础怪，Benchmark 走这条
        [SerializeField] Transform spawnRoot;

        [Header("配置")]
        [SerializeField] WaveConfig config;

        [Header("波次参数（运行期工作副本，初始值来自配置）")]
        [SerializeField] float baseInterval = 0.55f;
        [SerializeField] float minInterval = 0.08f;
        [SerializeField] float spawnRadius = 11f;

        [SerializeField] float batchStepSeconds = 25f;
        [SerializeField] float intervalDecayPerSecond = 0.008f;

        readonly Dictionary<EnemyConfig, Stack<Enemy>> _freeByType = new Dictionary<EnemyConfig, Stack<Enemy>>();
        readonly Dictionary<EnemyConfig, GameObject> _prefabByType = new Dictionary<EnemyConfig, GameObject>();
        readonly List<EnemyConfig> _queue = new List<EnemyConfig>(512);
        int _queueIndex;
        EnemyConfig _defaultConfig;
        float _timer;
        float _waveElapsed;   // 本波战斗已进行秒数（不用全局 Elapsed，避免跨波累计导致越刷越快）
        bool _stopped;

        public float SpawnRadius
        {
            get { return spawnRadius; }
            set { spawnRadius = value; }
        }

        /// <summary>本波配额是否已全部出完。</summary>
        public bool IsQuotaDrained { get { return _queueIndex >= _queue.Count; } }
        public int TotalQuota { get { return _queue.Count; } }
        public int RemainingQuota { get { return Mathf.Max(0, _queue.Count - _queueIndex); } }

        void Awake()
        {
            Current = this;
            ApplyConfig();
            RegisterDefaultPrefab();
        }

        void RegisterDefaultPrefab()
        {
            if (enemyPrefab == null) return;
            if (_defaultConfig == null)
            {
                var e = enemyPrefab.GetComponent<Enemy>();
                if (e != null) _defaultConfig = e.Config;
            }
            if (_defaultConfig != null) _prefabByType[_defaultConfig] = enemyPrefab;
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
            if (IsQuotaDrained) return;

            float dt = Time.deltaTime;
            _waveElapsed += dt;
            _timer -= dt;
            if (_timer > 0f) return;

            _timer = Mathf.Max(minInterval, baseInterval - _waveElapsed * intervalDecayPerSecond);

            int batch = 1 + Mathf.FloorToInt(_waveElapsed / Mathf.Max(1f, batchStepSeconds));
            for (int i = 0; i < batch && !IsQuotaDrained; i++) SpawnOne();
        }

        public void StopSpawning()
        {
            _stopped = true;
        }

        /// <summary>按波次定义重建配额队列与类型映射（波次表里加一行即可换敌人组成）。</summary>
        public void ApplyWave(WaveDefinition wave)
        {
            if (wave == null) return;
            baseInterval = wave.baseInterval;
            minInterval = wave.minInterval;
            spawnRadius = wave.spawnRadius;
            batchStepSeconds = wave.batchStepSeconds;
            intervalDecayPerSecond = wave.intervalDecayPerSecond;

            _queue.Clear();
            _queueIndex = 0;
            _waveElapsed = 0f;
            _timer = 0f;
            _prefabByType.Clear();
            RegisterDefaultPrefab();

            if (wave.entries != null)
            {
                for (int i = 0; i < wave.entries.Length; i++)
                {
                    var entry = wave.entries[i];
                    if (entry == null || entry.config == null || entry.prefab == null || entry.count <= 0)
                        continue;
                    _prefabByType[entry.config] = entry.prefab;
                    for (int k = 0; k < entry.count; k++) _queue.Add(entry.config);
                }
            }

            ShuffleQueue();
        }

        /// <summary>固定种子洗牌：同一波出怪序列可复现，方便回归与录屏对比。</summary>
        void ShuffleQueue()
        {
            var rng = new System.Random(7319);
            for (int i = _queue.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                EnemyConfig tmp = _queue[i];
                _queue[i] = _queue[j];
                _queue[j] = tmp;
            }
        }

        public void RestartSpawn()
        {
            _stopped = false;
            _waveElapsed = 0f;
            _timer = 0f;
        }

        public void SpawnOne()
        {
            if (IsQuotaDrained) return;
            Vector2 dir = Random.insideUnitCircle.normalized;
            if (dir.sqrMagnitude < 0.01f) dir = Vector2.right;

            var pos = new Vector3(dir.x * spawnRadius * 1.7f, dir.y * spawnRadius, 0f);
            SpawnAt(pos, _queue[_queueIndex++]);
        }

        /// <summary>默认基础怪入口，供 BenchmarkRunner 直接刷固定数量，不消耗波次配额。</summary>
        public void SpawnAt(Vector3 pos)
        {
            RegisterDefaultPrefab();
            SpawnAt(pos, _defaultConfig);
        }

        public void SpawnAt(Vector3 pos, EnemyConfig enemyConfig)
        {
            Get(enemyConfig, pos);
        }

        Enemy Get(EnemyConfig enemyConfig, Vector3 pos)
        {
            GameObject prefab = null;
            if (enemyConfig != null && !_prefabByType.TryGetValue(enemyConfig, out prefab))
                prefab = enemyPrefab;
            if (prefab == null)
            {
                Debug.LogError("[Overrun] EnemySpawner 找不到 " + (enemyConfig != null ? enemyConfig.id : "null") + " 的预制体");
                return null;
            }

            Enemy enemy = null;
            Stack<Enemy> pool;
            if (enemyConfig != null && _freeByType.TryGetValue(enemyConfig, out pool) && pool.Count > 0)
                enemy = pool.Pop();
            else
                enemy = Create(prefab);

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

            var key = enemy.Config != null ? enemy.Config : _defaultConfig;
            if (key == null) return;

            Stack<Enemy> pool;
            if (!_freeByType.TryGetValue(key, out pool))
            {
                pool = new Stack<Enemy>(256);
                _freeByType.Add(key, pool);
            }
            pool.Push(enemy);
        }

        /// <summary>清场：把场上所有敌人归还各自类型的池子。</summary>
        public void ReleaseAll()
        {
            var list = EntityRegistry.Enemies;
            for (int i = list.Count - 1; i >= 0; i--) Release(list[i]);
        }

        Enemy Create(GameObject prefab)
        {
            var go = Instantiate(prefab, spawnRoot != null ? spawnRoot : transform);
            return go.GetComponent<Enemy>();
        }
    }
}
