using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Overrun
{
    /// <summary>
    /// 首局引导：从黑暗中浮现的皱纸条（手绘操作说明 + SURVIVE）。
    /// 点击纸条（或按 Space/回车）后播放烧毁序列，末段屏幕压黑，再切进 Main。
    /// 挂在 StartScene Canvas 下的 IntroNoteGuide 根物体上（平时 SetActive(false)，不干扰菜单）。
    /// 全部使用 unscaled 时间，避免 timeScale 残留导致动画卡死。
    /// </summary>
    public class IntroNoteGuide : MonoBehaviour
    {
        [Header("UI 引用")]
        [SerializeField] Image blackOverlay;   // 全屏黑遮罩（压暗冻土背景），兼作点击拦截层
        [SerializeField] Image vignetteImage;  // 冷黑暗角，让视线聚到纸条（sprite 运行时生成）
        [SerializeField] Image shadowImage;    // 纸条下方的柔和投影（sprite 运行时生成）
        [SerializeField] Image noteImage;      // 纸条本体（256x160 原图，4x 显示）
        [SerializeField] BgmPlayer startBgm;   // 可空：菜单 BGM，引导期间压弱、压黑时淡出

        [Header("烧毁序列与音效")]
        [SerializeField] Sprite[] burnFrames;  // 9 帧，00 为完整纸条
        [SerializeField] AudioClip burnClip;
        [SerializeField] float[] burnFrameDurations = { 0.14f, 0.10f, 0.10f, 0.10f, 0.10f, 0.10f, 0.10f, 0.10f, 0.16f };
        [SerializeField] float burnVolume = 0.85f;
        [SerializeField] string mainSceneName = "Main";

        [Header("节奏参数")]
        [SerializeField] float emergeDuration = 0.85f;    // 浮现总时长
        [SerializeField] float clickCooldown = 0.35f;     // 出现后多久才响应点击（防连点直接烧掉）
        [SerializeField] float pressBlackDuration = 0.25f;// 末段压黑时长
        [SerializeField] float idleBlackAlpha = 0.45f;    // 待机时黑底不透明度（0.45 透出 StartScene 冰原泥地，Linear 空间下约压暗一半感知亮度）
        [SerializeField] float vignetteAlpha = 0.28f;     // 暗角最大不透明度（贴图边缘处的 alpha）
        [SerializeField] float shadowAlpha = 0.5f;        // 纸条投影浓度
        [SerializeField] GameObject[] hideDuringGuide;    // 引导期间隐藏的菜单元素（标题、按钮等），让背后只剩冻土泥地

        [Header("调试")]
        [SerializeField] bool debugAlwaysShow;            // 勾上后无视 runs 每次都播（方便预览验收，验收完取消）

        AudioSource audioSource;
        RectTransform noteRect;
        RectTransform shadowRect;
        Vector2 shadowBasePos;
        bool running;
        bool advanceRequested;

        public bool IsRunning { get { return running; } }
        public bool DebugAlwaysShow { get { return debugAlwaysShow; } }

        void Awake()
        {
            EnsureRefs();
        }

        void EnsureRefs()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (audioSource != null)
            {
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0f;
                audioSource.ignoreListenerPause = true;
            }
            if (noteImage != null) noteRect = noteImage.rectTransform;
            if (shadowImage != null)
            {
                shadowRect = shadowImage.rectTransform;
                shadowBasePos = shadowRect.anchoredPosition;
                if (shadowImage.sprite == null) shadowImage.sprite = BuildShadowSprite();
            }
            if (vignetteImage != null && vignetteImage.sprite == null)
            {
                vignetteImage.sprite = BuildVignetteSprite(vignetteAlpha);
                var c = vignetteImage.color; c.r = 0f; c.g = 0f; c.b = 0f; c.a = 0f;
                vignetteImage.color = c;
            }
            if (shadowImage != null)
            {
                var c = shadowImage.color; c.r = 0f; c.g = 0f; c.b = 0f; c.a = 0f;
                shadowImage.color = c;
            }
        }

        // 柔和投影贴图：中间实心、外圈渐隐的圆角矩形（白 RGB + alpha 渐变，颜色由 Image.color 决定）
        static Sprite shadowSpriteCache;
        static Sprite BuildShadowSprite()
        {
            if (shadowSpriteCache != null) return shadowSpriteCache;
            const int N = 128;
            const float inner = 0.36f; // 归一化半宽，内部全不透明，之后线性淡出
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float u = Mathf.Abs(x + 0.5f - N * 0.5f) / (N * 0.5f);
                float v = Mathf.Abs(y + 0.5f - N * 0.5f) / (N * 0.5f);
                float d = Mathf.Max(u, v);
                float a = Mathf.Clamp01((1f - d) / (1f - inner));
                a = a * a * (3f - 2f * a);
                px[y * N + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
            tex.SetPixels32(px); tex.Apply(false, true);
            shadowSpriteCache = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
            shadowSpriteCache.hideFlags = HideFlags.DontSave;
            return shadowSpriteCache;
        }

        // 径向暗角贴图：中心 alpha 0，四角最重（与预览公式一致，叠在黑底之外）
        static Sprite vignetteSpriteCache;
        static float vignetteCacheStrength = -1f;
        static Sprite BuildVignetteSprite(float strength)
        {
            if (vignetteSpriteCache != null && Mathf.Abs(vignetteCacheStrength - strength) < 0.001f) return vignetteSpriteCache;
            const int N = 256;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = (x + 0.5f) / N * 2f - 1f;
                float dy = ((y + 0.5f) / N * 2f - 1f) - 0.04f;
                float r2 = Mathf.Min(dx * dx * 0.75f + dy * dy * 0.85f, 1.6f);
                float f = Mathf.Clamp01((r2 - 0.15f) / 1.1f);
                float a = strength * Mathf.Pow(f, 1.4f);
                px[y * N + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
            tex.SetPixels32(px); tex.Apply(false, true);
            vignetteSpriteCache = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
            vignetteSpriteCache.hideFlags = HideFlags.DontSave;
            vignetteCacheStrength = strength;
            return vignetteSpriteCache;
        }

        /// <summary>由 StartMenu 调用；也可右键组件菜单测试。</summary>
        [ContextMenu("立即播放引导")]
        public void Play()
        {
            if (running) return;
            EnsureRefs();
            if (burnFrames == null || burnFrames.Length == 0)
            {
                Debug.LogWarning("[Overrun] IntroNoteGuide 未配置 burnFrames，直接进 Main");
                SceneManager.LoadScene(mainSceneName);
                return;
            }

            running = true;
            advanceRequested = false;
            // 引导结束直接切进 Main，这里隐藏后不恢复（不干扰后续菜单状态，因为本场景随即卸载）
            if (hideDuringGuide != null)
            {
                foreach (var go in hideDuringGuide)
                    if (go != null) go.SetActive(false);
            }
            gameObject.SetActive(true);
            StopAllCoroutines();
            StartCoroutine(RunGuide());
        }

        /// <summary>请求推进到烧毁阶段（玩家点击等价；也供自动化测试/按钮绑定调用）。</summary>
        public void RequestAdvance()
        {
            advanceRequested = true;
        }

        IEnumerator RunGuide()
        {
            // 初始状态：纸、投影、暗角全透明，黑底 0（从清晰的冻土泥地上浮现压暗）
            SetAlpha(noteImage, 0f);
            SetAlpha(shadowImage, 0f);
            SetAlpha(vignetteImage, 0f);
            SetAlpha(blackOverlay, 0f);
            if (noteRect != null) noteRect.anchoredPosition = Vector2.zero;
            if (burnFrames.Length > 0) noteImage.sprite = burnFrames[0];

            if (startBgm != null) startBgm.OnGuideBegin();

            // 1) 浮现
            float t = 0f;
            float dur = Mathf.Max(0.1f, emergeDuration);
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float bu = Mathf.Clamp01(t / 0.38f);
                SetAlpha(blackOverlay, idleBlackAlpha * Smooth(bu));

                float nu = Mathf.Clamp01((t - 0.12f) / (dur - 0.12f));
                float eased = 1f - Mathf.Pow(1f - nu, 3f);
                float noteA = Mathf.SmoothStep(0f, 1f, nu);
                SetAlpha(noteImage, noteA);
                SetAlpha(shadowImage, shadowAlpha * noteA);
                SetAlpha(vignetteImage, Smooth(bu));
                if (noteRect != null) noteRect.localScale = Vector3.one * Mathf.Lerp(0.93f, 1f, eased);
                yield return null;
            }
            SetAlpha(noteImage, 1f);
            if (noteRect != null) noteRect.localScale = Vector3.one;

            // 2) 等待点击（冷却 + 避免触发开始按钮的同一次点击）
            float startWait = Time.unscaledTime;
            while (Time.unscaledTime - startWait < clickCooldown)
                yield return null;

            bool clicked = false;
            while (!clicked)
            {
                // 轻微呼吸，避免静止死板
                float pulse = 1f + 0.006f * Mathf.Sin(Time.unscaledTime * 2.4f);
                if (noteRect != null) noteRect.localScale = Vector3.one * pulse;

                if (advanceRequested || Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
                    clicked = true;
                yield return null;
            }

            // 3) 烧毁序列
            if (audioSource != null && burnClip != null)
                audioSource.PlayOneShot(burnClip, burnVolume);

            int n = burnFrames.Length;
            float total = 0f;
            for (int i = 0; i < n; i++) total += DurationOf(i);
            total = Mathf.Max(0.05f, total);

            float elapsed = 0f;
            bool bgmFaded = false;
            for (int i = 0; i < n; i++)
            {
                noteImage.sprite = burnFrames[i];
                float d = Mathf.Max(0.01f, DurationOf(i));
                float local = 0f;
                while (local < d)
                {
                    float dt = Time.unscaledDeltaTime;
                    local += dt;
                    elapsed += dt;
                    float p = Mathf.Clamp01(elapsed / total);
                    float remain = Mathf.Max(0f, total - elapsed);
                    float press = Mathf.Clamp01((pressBlackDuration - remain) / Mathf.Max(0.01f, pressBlackDuration));

                    if (!bgmFaded && press > 0f)
                    {
                        bgmFaded = true;
                        if (startBgm != null) startBgm.OnGuideFadeOut();
                    }
                    // 黑底压暗：待机 0.45（透出冻土）-> 末段全黑 1.0
                    SetAlpha(blackOverlay, Mathf.Lerp(idleBlackAlpha, 1f, press));
                    // 投影随纸面烧掉而变淡，末段收掉
                    SetAlpha(shadowImage, shadowAlpha * (1f - p * 0.85f) * (1f - press));
                    // 纸面轻微颤动（越烧越明显）
                    if (noteRect != null)
                    {
                        float amp = Mathf.Lerp(0.6f, 3.5f, p);
                        noteRect.anchoredPosition = new Vector2(
                            (Mathf.PerlinNoise(elapsed * 31f, 1.7f) - 0.5f) * 2f * amp,
                            (Mathf.PerlinNoise(elapsed * 29f, 4.3f) - 0.5f) * 2f * amp);
                    }
                    yield return null;
                }
            }

            // 4) 收尾压黑，切场景（黑底全黑再切，避免突然跳亮）
            SetAlpha(blackOverlay, 1f);
            SetAlpha(shadowImage, 0f);
            SetAlpha(noteImage, 0f);
            float hold = 0.08f;
            while (hold > 0f)
            {
                hold -= Time.unscaledDeltaTime;
                yield return null;
            }
            Time.timeScale = 1f;
            SceneManager.LoadScene(mainSceneName);
        }

        float DurationOf(int index)
        {
            if (burnFrameDurations != null && index < burnFrameDurations.Length)
                return Mathf.Max(0.01f, burnFrameDurations[index]);
            return 0.1f;
        }

        static float Smooth(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
        }

        static void SetAlpha(Image img, float a)
        {
            if (img == null) return;
            var c = img.color;
            c.a = Mathf.Clamp01(a);
            img.color = c;
        }
    }
}
