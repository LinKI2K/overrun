using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace Overrun
{
    /// <summary>
    /// 结算面板呼出动画：遮罩原地淡入 → 面板从右侧滑入屏幕中央 → 落位轻微 Q 弹；
    /// 面板停稳后，结算文本与按钮依次从无到有浮现。
    /// 结算时 Time.timeScale = 0，序列用 ManualUpdate 按真实时间推进，并封顶单帧步长防止长帧跳过动画。
    /// </summary>
    public class ResultPanelAnimator : MonoBehaviour
    {
        [Header("引用")]
        [SerializeField] RectTransform panel;            // ResultBackground
        [SerializeField] Image dimImage;                 // ResultPanel 根节点遮罩
        [SerializeField] RectTransform resultText;       // 结算文本
        [SerializeField] RectTransform restartButton;    // 重新开始按钮
        [SerializeField] RectTransform startMenuButton;  // 返回开始界面按钮

        [Header("滑入")]
        [SerializeField] float fadeDuration = 0.16f;
        [SerializeField] float slideDuration = 0.34f;
        [SerializeField] float offScreenMargin = 80f;
        [SerializeField] float maxDeltaStep = 0.05f;   // 单帧步长上限，防止长帧把整段动画一步推完

        [Header("Q 弹（轻微）")]
        [SerializeField] float bounceAmplitudeX = 0.04f;
        [SerializeField] float bounceAmplitudeY = 0.07f;
        [SerializeField] float bounceFrequencyHz = 5f;
        [SerializeField] float bounceDamping = 11f;
        [SerializeField] float bounceStopAmplitude = 0.003f;

        [Header("UI 浮现")]
        [SerializeField] float uiFadeDuration = 0.16f;
        [SerializeField] float textRise = 14f;
        [SerializeField] float textRiseDuration = 0.22f;
        [SerializeField] float buttonPopScale = 0.88f;
        [SerializeField] float buttonPopDuration = 0.22f;
        [SerializeField] float textDelay = 0f;
        [SerializeField] float restartDelay = 0.08f;
        [SerializeField] float startMenuDelay = 0.14f;

        Vector2 _panelBasePos;
        Vector3 _panelBaseScale;
        Vector2 _textBasePos;
        Vector3 _restartBaseScale;
        Vector3 _startMenuBaseScale;
        float _restDimAlpha;

        CanvasGroup _textGroup;
        CanvasGroup _restartGroup;
        CanvasGroup _startMenuGroup;

        Sequence _seq;

        void Awake()
        {
            if (panel != null)
            {
                _panelBasePos = panel.anchoredPosition;
                _panelBaseScale = panel.localScale;
            }
            if (dimImage != null) _restDimAlpha = dimImage.color.a;

            if (resultText != null)
            {
                _textBasePos = resultText.anchoredPosition;
                _textGroup = EnsureGroup(resultText.gameObject);
            }
            if (restartButton != null)
            {
                _restartBaseScale = restartButton.localScale;
                _restartGroup = EnsureGroup(restartButton.gameObject);
            }
            if (startMenuButton != null)
            {
                _startMenuBaseScale = startMenuButton.localScale;
                _startMenuGroup = EnsureGroup(startMenuButton.gameObject);
            }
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

        /// <summary>由 MainUIController 在结算面板激活、文本刷新后调用。</summary>
        public void PlayShow()
        {
            if (panel == null || dimImage == null) return;

            if (_seq != null && _seq.IsActive()) _seq.Kill(false);

            // 复位面板本体，并计算右侧屏外起点（画布半宽 + 面板半宽 + 余量），任何宽高比都能完整从屏外滑入
            panel.anchoredPosition = _panelBasePos;
            panel.localScale = _panelBaseScale;

            float canvasWidth = 0f;
            var canvas = GetComponentInParent<Canvas>();
            if (canvas != null) canvasWidth = ((RectTransform)canvas.transform).rect.width;
            if (canvasWidth <= 1f) canvasWidth = ((RectTransform)transform).rect.width;
            if (canvasWidth <= 1f) canvasWidth = 1920f;
            float halfPanelWidth = panel.rect.width * Mathf.Abs(_panelBaseScale.x) * 0.5f;
            float offsetX = canvasWidth * 0.5f + halfPanelWidth + offScreenMargin;
            Vector2 startPos = _panelBasePos + new Vector2(offsetX, 0f);

            SetDimAlpha(0f);
            panel.anchoredPosition = startPos;

            // UI 一律先隐藏（透明 + 不可交互）
            if (_textGroup != null)
            {
                _textGroup.alpha = 0f;
                _textGroup.interactable = false;
                _textGroup.blocksRaycasts = false;
                resultText.anchoredPosition = _textBasePos + Vector2.down * textRise;
            }
            HideButton(restartButton, _restartGroup, _restartBaseScale);
            HideButton(startMenuButton, _startMenuGroup, _startMenuBaseScale);

            float ratio = Mathf.Max(bounceAmplitudeY, 0.0001f) / Mathf.Max(bounceStopAmplitude, 0.0001f);
            float springDuration = Mathf.Max(0.01f, Mathf.Log(ratio) / Mathf.Max(bounceDamping, 0.01f));
            float panelDone = slideDuration + springDuration;

            _seq = DOTween.Sequence();
            _seq.SetUpdate(UpdateType.Manual);
            _seq.SetLink(gameObject);
            _seq.Join(dimImage.DOFade(_restDimAlpha, fadeDuration).SetEase(Ease.OutQuad));
            _seq.Join(panel.DOAnchorPos(_panelBasePos, slideDuration).SetEase(Ease.OutCubic));
            _seq.Append(DOTween.To(() => 0f, ApplySpring, springDuration, springDuration).SetEase(Ease.Linear));

            // 面板停稳后 UI 依次浮现：文本先上浮淡入，两个按钮随后带轻微缩放弹出
            if (_textGroup != null)
            {
                float t0 = panelDone + textDelay;
                _seq.Insert(t0, _textGroup.DOFade(1f, uiFadeDuration).SetEase(Ease.OutQuad));
                _seq.Insert(t0, resultText.DOAnchorPos(_textBasePos, textRiseDuration).SetEase(Ease.OutCubic));
            }
            if (_restartGroup != null)
            {
                float t0 = panelDone + restartDelay;
                _seq.Insert(t0, _restartGroup.DOFade(1f, uiFadeDuration).SetEase(Ease.OutQuad));
                _seq.Insert(t0, restartButton.DOScale(_restartBaseScale, buttonPopDuration).SetEase(Ease.OutBack, 0.8f));
            }
            if (_startMenuGroup != null)
            {
                float t0 = panelDone + startMenuDelay;
                _seq.Insert(t0, _startMenuGroup.DOFade(1f, uiFadeDuration).SetEase(Ease.OutQuad));
                _seq.Insert(t0, startMenuButton.DOScale(_startMenuBaseScale, buttonPopDuration).SetEase(Ease.OutBack, 0.8f));
            }

            _seq.OnComplete(() =>
            {
                _seq = null;
                RestoreRestState();
            });
        }

        static CanvasGroup EnsureGroup(GameObject go)
        {
            var g = go.GetComponent<CanvasGroup>();
            return g != null ? g : go.AddComponent<CanvasGroup>();
        }

        void HideButton(RectTransform rt, CanvasGroup group, Vector3 baseScale)
        {
            if (rt == null || group == null) return;
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
            rt.localScale = baseScale * buttonPopScale;
        }

        void ApplySpring(float b)
        {
            if (panel == null) return;
            float env = Mathf.Exp(-bounceDamping * b) * Mathf.Sin(2f * Mathf.PI * bounceFrequencyHz * b);
            panel.localScale = new Vector3(_panelBaseScale.x * (1f + bounceAmplitudeX * env),
                                           _panelBaseScale.y * (1f - bounceAmplitudeY * env),
                                           _panelBaseScale.z);
        }

        void RestoreRestState()
        {
            if (panel != null)
            {
                panel.anchoredPosition = _panelBasePos;
                panel.localScale = _panelBaseScale;
            }
            if (dimImage != null) SetDimAlpha(_restDimAlpha);

            if (resultText != null && _textGroup != null)
            {
                resultText.anchoredPosition = _textBasePos;
                SetGroupVisible(_textGroup, true);
            }
            if (restartButton != null && _restartGroup != null)
            {
                restartButton.localScale = _restartBaseScale;
                SetGroupVisible(_restartGroup, true);
            }
            if (startMenuButton != null && _startMenuGroup != null)
            {
                startMenuButton.localScale = _startMenuBaseScale;
                SetGroupVisible(_startMenuGroup, true);
            }
        }

        static void SetGroupVisible(CanvasGroup g, bool visible)
        {
            g.alpha = visible ? 1f : 0f;
            g.interactable = visible;
            g.blocksRaycasts = visible;
        }

        void SetDimAlpha(float alpha)
        {
            var c = dimImage.color;
            c.a = alpha;
            dimImage.color = c;
        }
    }
}
