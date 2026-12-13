using UnityEngine;

namespace Overrun
{
    /// <summary>
    /// 波次刷怪：随时间加快出怪频率与单批数量，敌人从画面外环形方向进入。
    /// 敌人从场景里挂好的预制体实例化。
    /// </summary>
    public class EnemySpawner : MonoBehaviour
    {
        [Header("预制体与挂点")]
        [SerializeField] GameObject enemyPrefab;
        [SerializeField] Transform spawnRoot;

        [Header("波次参数")]
        [SerializeField] float baseInterval = 0.55f;
        [SerializeField] float minInterval = 0.08f;
        [SerializeField] float spawnRadius = 11f;

        float _timer;
        bool _stopped;

        public float SpawnRadius
        {
            get { return spawnRadius; }
            set { spawnRadius = value; }
        }

        void Update()
        {
            if (_stopped) return;
            if (GameManager.I != null && GameManager.I.IsOver) return;

            _timer -= Time.deltaTime;
            if (_timer > 0f) return;

            float elapsed = GameManager.I != null ? GameManager.I.Elapsed : 0f;
            _timer = Mathf.Max(minInterval, baseInterval - elapsed * 0.008f);

            int batch = 1 + Mathf.FloorToInt(elapsed / 25f);
            for (int i = 0; i < batch; i++) SpawnOne();
        }

        public void StopSpawning()
        {
            _stopped = true;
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
            if (enemyPrefab == null)
            {
                Debug.LogError("[Overrun] EnemySpawner 的 enemyPrefab 没有赋值");
                return;
            }

            Instantiate(enemyPrefab, pos, Quaternion.identity, spawnRoot != null ? spawnRoot : transform);
        }
    }
}
