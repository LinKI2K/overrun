using UnityEngine;

namespace Overrun
{
    /// <summary>
    /// 全局对局状态。引用在场景里拖好，不再由代码创建对象。
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager I;

        [Header("场景引用")]
        [SerializeField] PlayerController player;
        [SerializeField] AutoWeapon weapon;
        [SerializeField] EnemySpawner spawner;

        public bool IsOver { get; private set; }
        public float Elapsed { get; private set; }
        public int Kills { get; private set; }

        public PlayerController Player => player;
        public AutoWeapon Weapon => weapon;
        public EnemySpawner Spawner => spawner;

        void Awake()
        {
            I = this;

            // 引用没拖全时兜底，避免空引用
            if (player == null) player = FindObjectOfType<PlayerController>();
            if (weapon == null) weapon = FindObjectOfType<AutoWeapon>();
            if (spawner == null) spawner = FindObjectOfType<EnemySpawner>();
        }

        void Update()
        {
            if (!IsOver) Elapsed += Time.deltaTime;
        }

        public void AddKill()
        {
            Kills++;
        }

        public void GameOver()
        {
            if (IsOver) return;
            IsOver = true;
            if (spawner != null) spawner.StopSpawning();
            Debug.Log("[Overrun] GameOver 存活 " + Elapsed.ToString("0.0") + "s 击杀 " + Kills);
        }

        public void Restart()
        {
            IsOver = false;
            Elapsed = 0f;
            Kills = 0;

            var enemies = FindObjectsOfType<Enemy>();
            for (int i = 0; i < enemies.Length; i++) Destroy(enemies[i].gameObject);

            var bullets = FindObjectsOfType<Bullet>();
            for (int i = 0; i < bullets.Length; i++) Destroy(bullets[i].gameObject);

            if (player != null) player.ResetPlayer();
            if (spawner != null) spawner.RestartSpawn();
        }
    }
}
