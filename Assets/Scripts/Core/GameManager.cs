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
        [SerializeField] WaveDirector waveDirector;

        public bool IsOver { get; private set; }
        public bool RunCompleted { get; private set; }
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
            if (waveDirector == null) waveDirector = FindObjectOfType<WaveDirector>();
        }

        void Update()
        {
            if (!IsOver) Elapsed += Time.deltaTime;

            // L1：敌人不再各自 Update，由这里按时间片批量驱动
            EnemyUpdater.Tick(Time.deltaTime);
        }

        public void AddKill()
        {
            Kills++;
        }

        public void GameOver()
        {
            if (IsOver) return;
            IsOver = true;
            RunCompleted = false;
            Time.timeScale = 0f;
            if (spawner != null) spawner.StopSpawning();
            if (SfxSystem.I != null) SfxSystem.I.PlayGameOver();

            var wave = waveDirector != null ? waveDirector.WaveNumber : 1;
            var rating = waveDirector != null ? waveDirector.LastRating.ToString() : CardRarity.C.ToString();
            SaveService.RecordRun(wave, Elapsed, Kills, rating);

            Debug.Log("[Overrun] 玩家死亡 存活 " + Elapsed.ToString("0.0") + "s 击杀 " + Kills);
        }

        /// <summary>三波全部完成，与玩家死亡区分；结算界面按 R 返回开始场景。</summary>
        public void CompleteRun()
        {
            if (IsOver) return;
            IsOver = true;
            RunCompleted = true;
            Time.timeScale = 0f;
            if (spawner != null) spawner.StopSpawning();
            if (SfxSystem.I != null) SfxSystem.I.PlayVictory();

            var wave = waveDirector != null ? waveDirector.WaveNumber : 1;
            var rating = waveDirector != null ? waveDirector.LastRating.ToString() : CardRarity.C.ToString();
            SaveService.RecordRun(wave, Elapsed, Kills, rating);

            Debug.Log("[Overrun] 三波完成 存活 " + Elapsed.ToString("0.0") + "s 击杀 " + Kills);
        }

        public void Restart()
        {
            Time.timeScale = 1f;
            if (SfxSystem.I != null) SfxSystem.I.StopAll();
            IsOver = false;
            RunCompleted = false;
            Elapsed = 0f;
            Kills = 0;

            // L1：清场归还对象池，不再 Destroy（也顺手去掉两处 FindObjectsOfType）
            if (spawner != null) spawner.ReleaseAll();
            if (weapon != null) weapon.ReleaseAll();
            EnemyUpdater.ResetSlices();
            Enemy.RuntimeHpMul = 1f;
            Enemy.RuntimeSpeedMul = 1f;

            if (player != null) player.ResetPlayer();
            if (weapon != null) weapon.ResetRuntimeModifiers();
            if (DamageNumberSystem.I != null) DamageNumberSystem.I.ClearAll();
            if (AirStrikeSystem.I != null) AirStrikeSystem.I.ClearAll();

            if (waveDirector != null)
                waveDirector.ResetRun();
            else if (spawner != null)
                spawner.RestartSpawn();
        }
    }
}
