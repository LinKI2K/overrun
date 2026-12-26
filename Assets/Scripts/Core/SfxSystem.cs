using UnityEngine;

namespace Overrun
{
    /// <summary>
    /// 全局音效播放（场景单例）：枪口/击杀/翻滚/选卡/波次/空袭/结算统一入口。
    /// 全部走 AudioSource.PlayOneShot（无 Instantiate、无 GC）；枪口单独一个 AudioSource 做 ±5% 变调防连发呆板。
    /// 暂停（timeScale=0）不影响播放；重开时由 GameManager.Restart 调 StopAll 收掉残响。
    /// 跑分场景不挂本节点，与本组件无关。
    /// </summary>
    public class SfxSystem : MonoBehaviour
    {
        public static SfxSystem I { get; private set; }

        [Header("场景引用")]
        [SerializeField] AudioSource shootSource;   // 枪口专用：每次开火改 pitch
        [SerializeField] AudioSource sfxSource;     // 其余一次性音效

        [Header("音效片段")]
        [SerializeField] AudioClip shootClip;
        [SerializeField] AudioClip killClip;
        [SerializeField] AudioClip rollClip;
        [SerializeField] AudioClip cardPickClip;
        [SerializeField] AudioClip waveStartClip;
        [SerializeField] AudioClip waveClearClip;
        [SerializeField] AudioClip mortarWarnClip;
        [SerializeField] AudioClip mortarBlastClip;
        [SerializeField] AudioClip gameOverClip;
        [SerializeField] AudioClip victoryClip;

        [Header("表现")]
        [SerializeField] float volume = 1f;
        [SerializeField] float shootPitchJitter = 0.05f;

        void Awake()
        {
            I = this;
            if (shootSource != null) shootSource.playOnAwake = false;
            if (sfxSource != null) sfxSource.playOnAwake = false;
        }

        void OnDestroy()
        {
            if (I == this) I = null;
        }

        void Play(AudioClip clip)
        {
            if (clip == null || sfxSource == null) return;
            sfxSource.PlayOneShot(clip, volume);
        }

        /// <summary>AutoWeapon 每次开火（约 0.30s 一发）。pitch 轻微抖动，避免连发机械感。</summary>
        public void PlayShoot()
        {
            if (shootClip == null || shootSource == null) return;
            shootSource.pitch = 1f + Random.Range(-shootPitchJitter, shootPitchJitter);
            shootSource.PlayOneShot(shootClip, volume);
        }

        /// <summary>Enemy.Die（仅击杀，清场归还池不触发）。</summary>
        public void PlayKill() { Play(killClip); }

        /// <summary>PlayerRoll 起手。</summary>
        public void PlayRoll() { Play(rollClip); }

        /// <summary>补给卡选定（WaveDirector.PickCard）。</summary>
        public void PlayCardPick() { Play(cardPickClip); }

        /// <summary>波次进入战斗（WaveDirector.StartCombat）。</summary>
        public void PlayWaveStart() { Play(waveStartClip); }

        /// <summary>波次清场（WaveDirector.EndWave，最后一波由通关音收束，不播此音）。</summary>
        public void PlayWaveClear() { Play(waveClearClip); }

        /// <summary>空袭预警开始（AirStrikeSystem.SpawnStrike，时长对齐 0.9s）。</summary>
        public void PlayMortarWarn() { Play(mortarWarnClip); }

        /// <summary>空袭爆炸瞬间（AirStrikeSystem 进入 Blast）。</summary>
        public void PlayMortarBlast() { Play(mortarBlastClip); }

        /// <summary>玩家死亡（GameManager.GameOver）。</summary>
        public void PlayGameOver() { Play(gameOverClip); }

        /// <summary>三波通关（GameManager.CompleteRun）。</summary>
        public void PlayVictory() { Play(victoryClip); }

        /// <summary>重开时清掉所有在播音效，避免上一局的结算音拖进新局。</summary>
        public void StopAll()
        {
            if (shootSource != null) shootSource.Stop();
            if (sfxSource != null) sfxSource.Stop();
            if (shootSource != null) shootSource.pitch = 1f;
        }
    }
}
