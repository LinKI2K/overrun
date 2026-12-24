using UnityEngine;

namespace Overrun
{
    /// <summary>
    /// 受击反馈：冰红四边暗角闪现 + 8-bit 受击音效 + 相机短抖。
    /// 暗角常驻为相机子节点，只改 SpriteRenderer.color.a，不 Instantiate、不触发 Canvas 重建。
    /// PlayerController.TakeDamage 按 feedbackCooldown 节流后调用 Trigger()，
    /// 避免 touchDps 每帧持续扣血导致音效和闪屏糊成噪音。
    /// 跑分场景不挂本组件（或 Enabled=false），不产生开销。
    /// </summary>
    public class HitFeedbackSystem : MonoBehaviour
    {
        public static HitFeedbackSystem I { get; private set; }

        [Header("场景引用")]
        [SerializeField] SpriteRenderer vignette;
        [SerializeField] AudioSource audioSource;

        [Header("表现")]
        [SerializeField] AudioClip hitClip;
        [SerializeField] float peakAlpha = 0.75f;
        [SerializeField] float fadeTime = 0.2f;
        [SerializeField] float shakeDuration = 0.12f;
        [SerializeField] float shakeAmplitude = 0.14f;

        /// <summary>跑分时关掉即可。</summary>
        public bool Enabled = true;

        float _age;
        bool _active;

        void Awake()
        {
            I = this;
            ClearAll();
        }

        void OnDestroy()
        {
            if (I == this) I = null;
        }

        /// <summary>触发一次受击反馈，流程零托管分配。</summary>
        public void Trigger()
        {
            if (!Enabled) return;

            _age = 0f;
            _active = true;
            if (vignette != null) vignette.color = new Color(1f, 1f, 1f, peakAlpha);
            if (audioSource != null && hitClip != null) audioSource.PlayOneShot(hitClip);
            CameraFollow.AddShake(shakeDuration, shakeAmplitude);
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;   // 暂停时 timeScale=0，暗角原地冻结
            if (dt <= 0f || !_active) return;

            _age += dt;
            if (_age >= fadeTime)
            {
                ClearAll();
                return;
            }

            float u = _age / fadeTime;
            float alpha = peakAlpha * (1f - u * u * (3f - 2f * u));   // smoothstep 淡出
            if (vignette != null) vignette.color = new Color(1f, 1f, 1f, alpha);
        }

        /// <summary>重开/清场时立刻收掉暗角与抖动。</summary>
        public void ClearAll()
        {
            _active = false;
            _age = fadeTime;
            if (vignette != null) vignette.color = new Color(1f, 1f, 1f, 0f);
            CameraFollow.ResetShake();
        }
    }
}
