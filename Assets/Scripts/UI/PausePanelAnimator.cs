using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace Overrun
{
    /// <summary>
    /// 暂停面板呼出动画：遮罩原地淡入 + 内容整体从上方滑入屏幕中心 + 落位阻尼弹簧 Q 弹。
    /// 暂停时 Time.timeScale = 0，序列用 ManualUpdate 按真实时间推进，并封顶单帧步长防止长帧跳过动画。
    /// </summary>
    public class PausePanelAnimator : MonoBehaviour
    {
        [Header("引用")]
        [SerializeField] RectTransform content;   // 承载 pad 与两个按钮的满屏容器
        [SerializeField] Image dimImage;          // PausePanel 根节点的黑色遮罩

        [Header("滑入")]
        [SerializeField] float fadeDuration = 0.16f;
        [SerializeField] float slideDuration = 0.28f;
        [SerializeField] float offScreenMargin = 120f;   // 起始位置超出屏幕顶部的余量
        [SerializeField] float maxDeltaStep = 0.05f;     // 单帧步长上限，防止长帧把整段动画一步推完

        [Header("Q 弹（阻尼弹簧）")]
        [SerializeField] float bounceAmplitudeX = 0.09f;
        [SerializeField] float bounceAmplitudeY = 0.16f;
        [SerializeField] float bounceFrequencyHz = 5f;
        [SerializeField] float bounceDamping = 11f;
        [SerializeField] float bounceStopAmplitude = 0.003f;

        Vector2 _basePos;
        float _restAlpha;
        Sequence _seq;

        void Awake()
        {
            if (content != null) _basePos = content.anchoredPosition;
            if (dimImage != null) _restAlpha = dimImage.color.a;
        }

        void Update()
        {
            if (_seq == null || !_seq.IsActive()) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, maxDeltaStep);
            _seq.ManualUpdate(dt, dt);
        }

        void OnDisable()
        {
            if (_seq != null && _seq.IsActive()) _seq.Kill(false);
            _seq = null;
            RestoreRestState();
        }

        /// <summary>由 MainUIController.Pause() 在面板激活后调用。</summary>
        public void PlayShow()
        {
            if (content == null || dimImage == null) return;

            if (_seq != null && _seq.IsActive()) _seq.Kill(false);

            // 起始位置动态取画布高度 + 余量，保证任何宽高比下都完整在屏幕上方之外
            float canvasHeight = 0f;
            var canvas = content.GetComponentInParent<Canvas>();
            if (canvas != null) canvasHeight = ((RectTransform)canvas.transform).rect.height;
            if (canvasHeight <= 1f) canvasHeight = content.rect.height;
            if (canvasHeight <= 1f) canvasHeight = 1080f;
            Vector2 startPos = _basePos + Vector2.up * (canvasHeight + offScreenMargin);

            SetDimAlpha(0f);
            content.anchoredPosition = startPos;
            content.localScale = Vector3.one;

            float ratio = Mathf.Max(bounceAmplitudeY, 0.0001f) / Mathf.Max(bounceStopAmplitude, 0.0001f);
            float springDuration = Mathf.Max(0.01f, Mathf.Log(ratio) / Mathf.Max(bounceDamping, 0.01f));

            _seq = DOTween.Sequence();
            _seq.SetUpdate(UpdateType.Manual);
            _seq.SetLink(gameObject);
            _seq.Join(dimImage.DOFade(_restAlpha, fadeDuration).SetEase(Ease.OutQuad));
            _seq.Join(content.DOAnchorPos(_basePos, slideDuration).SetEase(Ease.OutCubic));
            _seq.Append(DOTween.To(() => 0f, ApplySpring, springDuration, springDuration).SetEase(Ease.Linear));
            _seq.OnComplete(() =>
            {
                content.localScale = Vector3.one;
                _seq = null;
            });
        }

        void ApplySpring(float b)
        {
            float env = Mathf.Exp(-bounceDamping * b) * Mathf.Sin(2f * Mathf.PI * bounceFrequencyHz * b);
            content.localScale = new Vector3(1f + bounceAmplitudeX * env, 1f - bounceAmplitudeY * env, 1f);
        }

        void RestoreRestState()
        {
            if (content != null)
            {
                content.anchoredPosition = _basePos;
                content.localScale = Vector3.one;
            }
            if (dimImage != null) SetDimAlpha(_restAlpha);
        }

        void SetDimAlpha(float alpha)
        {
            var c = dimImage.color;
            c.a = alpha;
            dimImage.color = c;
        }
    }
}
