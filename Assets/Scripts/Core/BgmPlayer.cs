using System.Collections;
using UnityEngine;

namespace Overrun
{
    /// <summary>
    /// 场景 BGM 播放器（每场景各挂一个，随场景销毁，不做 DontDestroyOnLoad）：
    ///  - 支持双轨同步循环（Main：Base 冷峻打底 + Upgrade 后段升级层），两轨同帧 Play 严格对齐。
    ///  - 按 WaveDirector.WaveNumber 自动淡入/淡出升级层（重开 ResetRun 后自动回到单层）。
    ///  - 选卡暂停或 timeScale=0 时自动把两轨低通压到闷音 cutoff（用 unscaledDeltaTime，暂停时平滑照样走）。
    ///  - StartScene 引导联动：OnGuideBegin 压窄低通让位给纸条，OnGuideFadeOut 随压黑淡出。
    /// </summary>
    public class BgmPlayer : MonoBehaviour
    {
        [Header("音源（双轨时 upgradeSource 必填；单轨留空）")]
        [SerializeField] AudioSource baseSource;
        [SerializeField] AudioSource upgradeSource;
        [SerializeField] AudioLowPassFilter baseFilter;
        [SerializeField] AudioLowPassFilter upgradeFilter;

        [Header("音量与分层")]
        [SerializeField] float volume = 0.5f;           // 基准音量
        [SerializeField] float upgradeRatio = 0.85f;    // 升级层相对基准音量比例（与试听台一致）
        [SerializeField] float startDelay = 0f;         // 场景加载后延迟起播秒数（切场景留白）
        [SerializeField] int upgradeFromWave = 0;       // WaveNumber >= 该值时叠入升级层；0 = 不启用自动分层

        [Header("低通参数")]
        [SerializeField] float lowpassCutoff = 420f;    // 选卡 / timeScale=0 时的闷音截止
        [SerializeField] float normalCutoff = 20000f;   // 正常截止

        WaveDirector waveDirector;
        float targetFadeScale = 1f;
        float fadeScale = 0f;
        float overrideCutoff = -1f;
        float upLevel;                  // 当前升级层混合比例 0..1
        bool playbackStarted;

        public bool IsPlaying { get { return baseSource != null && baseSource.isPlaying; } }
        public float CurrentBaseVolume { get { return baseSource != null ? baseSource.volume : 0f; } }
        public float CurrentUpgradeVolume { get { return upgradeSource != null ? upgradeSource.volume : 0f; } }
        public float CurrentCutoff { get { return baseFilter != null ? baseFilter.cutoffFrequency : 0f; } }

        void Awake()
        {
            waveDirector = FindFirstObjectByType<WaveDirector>();
            SetupSource(baseSource);
            SetupSource(upgradeSource);
            if (baseSource != null) baseSource.volume = 0f;
            if (upgradeSource != null) upgradeSource.volume = 0f;
        }

        void Start()
        {
            if (startDelay > 0f) StartCoroutine(StartAfterDelay());
            else StartPlayback();
        }

        static void SetupSource(AudioSource src)
        {
            if (src == null) return;
            src.playOnAwake = false;
            src.loop = true;
            src.spatialBlend = 0f;
            src.ignoreListenerPause = true;
        }

        IEnumerator StartAfterDelay()
        {
            float t = 0f;
            while (t < startDelay)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            StartPlayback();
        }

        void StartPlayback()
        {
            if (playbackStarted) return;
            playbackStarted = true;
            if (baseSource != null && baseSource.clip != null)
            {
                baseSource.Play();
                if (upgradeSource != null && upgradeSource.clip != null)
                {
                    // 与主轨同帧启动，保证相位对齐；loop 长度一致由音频生成保证
                    upgradeSource.Play();
                }
            }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;

            // 外部淡出淡入（引导开始压弱、结束淡出）
            float kFade = 1f - Mathf.Exp(-dt * 5f);
            fadeScale = Mathf.Lerp(fadeScale, targetFadeScale, kFade);
            if (playbackStarted && fadeScale < 0.001f && targetFadeScale <= 0f)
                fadeScale = 0f;

            // 升级层目标：按当前波数
            float targetUp = (upgradeFromWave > 0 && waveDirector != null && waveDirector.WaveNumber >= upgradeFromWave) ? 1f : 0f;
            upLevel = Mathf.MoveTowards(upLevel, targetUp, dt * 0.7f);   // 约 1.4s 淡入/出

            if (baseSource != null) baseSource.volume = Mathf.Clamp01(volume * fadeScale);
            if (upgradeSource != null) upgradeSource.volume = Mathf.Clamp01(volume * upgradeRatio * upLevel * fadeScale);

            // 低通：选卡 / 暂停 / 外部覆盖
            bool paused = Time.timeScale < 0.5f || (waveDirector != null && waveDirector.IsCardSelect);
            float targetCut = overrideCutoff > 0f ? overrideCutoff : (paused ? lowpassCutoff : normalCutoff);
            ApplyCutoff(targetCut, dt);
        }

        void ApplyCutoff(float targetCut, float dt)
        {
            float k = 1f - Mathf.Exp(-dt * 9f);
            if (baseFilter != null) baseFilter.cutoffFrequency = Mathf.Lerp(baseFilter.cutoffFrequency, targetCut, k);
            if (upgradeFilter != null) upgradeFilter.cutoffFrequency = Mathf.Lerp(upgradeFilter.cutoffFrequency, targetCut, k);
        }

        /// <summary>首局引导开始（纸条浮现）：BGM 压低闷进纸里，让位给烧纸音效。</summary>
        public void OnGuideBegin()
        {
            overrideCutoff = 950f;
            targetFadeScale = 0.55f;
        }

        /// <summary>引导末段压黑：低通继续收窄并快速淡出。</summary>
        public void OnGuideFadeOut()
        {
            overrideCutoff = 300f;
            targetFadeScale = 0f;
        }

        public void SetVolume(float v) { volume = Mathf.Clamp01(v); }
    }
}
