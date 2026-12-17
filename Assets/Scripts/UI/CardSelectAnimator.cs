using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace Overrun
{
    /// <summary>
    /// 选卡面板分发动画：进入选卡时三张卡缩到一半叠在屏幕中央，
    /// 再按 左 → 右 → 中 的顺序依次分发回各自位置并放大到原尺寸。
    /// 选卡时 Time.timeScale = 0，序列用 ManualUpdate 按真实时间推进，并封顶单帧步长防止长帧跳过动画。
    /// </summary>
    public class CardSelectAnimator : MonoBehaviour
    {
        [Header("引用")]
        [SerializeField] RectTransform[] slots;  // 顺序固定：[左, 中, 右]，对应 CardSlot_1/2/3
        [SerializeField] Image dimImage;         // CardSelectPanel 根节点遮罩

        [Header("分发")]
        [SerializeField] float fadeDuration = 0.16f;
        [SerializeField] float stackHold = 0.10f;    // 叠在中央的停顿
        [SerializeField] float flyDuration = 0.34f;  // 单张卡飞行 + 放大时长
        [SerializeField] float stagger = 0.18f;      // 相邻两张卡的起跑间隔
        [SerializeField] float stackScale = 0.5f;    // 堆叠时的缩放倍率（相对最终尺寸）
        [SerializeField] float maxDeltaStep = 0.05f; // 单帧步长上限，防止首帧卡顿的长帧把整段动画一步推完

        static readonly int[] DealOrder = { 0, 2, 1 }; // 左 → 右 → 中

        Vector3[] _finalPos;
        Vector3[] _finalScale;
        int[] _restSibling;
        float _restAlpha;
        Sequence _seq;

        void Awake()
        {
            if (dimImage != null) _restAlpha = dimImage.color.a;
            if (slots == null) return;

            int n = slots.Length;
            _finalPos = new Vector3[n];
            _finalScale = new Vector3[n];
            _restSibling = new int[n];
            for (int i = 0; i < n; i++)
            {
                if (slots[i] == null) continue;
                _finalPos[i] = slots[i].localPosition;
                _finalScale[i] = slots[i].localScale;
                _restSibling[i] = slots[i].GetSiblingIndex();
            }
        }

        void Update()
        {
            if (_seq == null || !_seq.IsActive()) return;
            // 手动推进：用真实时间但给单帧步长封顶。首次显示选卡时 UI/字体图集重建会造成长帧，
            // 若直接吃 Time.unscaledDeltaTime，整段序列会被一帧推完，看起来就是卡一下然后直接落位。
            float dt = Mathf.Min(Time.unscaledDeltaTime, maxDeltaStep);
            _seq.ManualUpdate(dt, dt);
        }

        void OnDisable()
        {
            if (_seq != null && _seq.IsActive()) _seq.Kill(false);
            _seq = null;
            // 关闭父物体期间不能改子节点兄弟顺序（Unity 会报错），这里只复原位姿与遮罩
            RestoreRestState(false);
        }

        /// <summary>由 MainUIController 在选卡面板激活、卡槽数据刷新后调用。</summary>
        public void PlayDeal()
        {
            if (slots == null || slots.Length == 0) return;

            if (_seq != null && _seq.IsActive()) _seq.Kill(false);

            // 堆叠层级（底 → 顶）：中 → 右 → 左，左卡先被发走时在最上层不穿帮
            if (slots.Length >= 3 && slots[0] != null && slots[1] != null && slots[2] != null)
            {
                slots[1].SetAsFirstSibling();
                slots[2].SetSiblingIndex(1);
                slots[0].SetSiblingIndex(2);
            }

            SetDimAlpha(0f);
            for (int i = 0; i < slots.Length; i++)
            {
                var rt = slots[i];
                if (rt == null) continue;
                // 面板 pivot 居中且铺满屏幕，本地原点即屏幕中心
                rt.localPosition = Vector3.zero;
                rt.localScale = _finalScale[i] * stackScale;
            }

            _seq = DOTween.Sequence();
            _seq.SetUpdate(UpdateType.Manual);
            _seq.SetLink(gameObject);
            if (dimImage != null)
                _seq.Join(dimImage.DOFade(_restAlpha, fadeDuration).SetEase(Ease.OutQuad));

            float startTime = stackHold;
            for (int o = 0; o < DealOrder.Length; o++)
            {
                int i = DealOrder[o];
                if (i >= slots.Length) continue;
                var rt = slots[i];
                if (rt == null || !rt.gameObject.activeSelf) continue;

                _seq.Insert(startTime, rt.DOLocalMove(_finalPos[i], flyDuration).SetEase(Ease.OutCubic));
                if (i == 1)
                {
                    // 中卡落位点就是屏幕中心，原地放大，缩放带一点回弹更精神
                    _seq.Insert(startTime, rt.DOScale(_finalScale[i], flyDuration).SetEase(Ease.OutBack, 0.8f));
                }
                else
                {
                    _seq.Insert(startTime, rt.DOScale(_finalScale[i], flyDuration).SetEase(Ease.OutCubic));
                }
                startTime += stagger;
            }

            _seq.OnComplete(() =>
            {
                _seq = null;
                RestoreRestState(true);
            });
        }

        void RestoreRestState(bool restoreSiblingOrder)
        {
            if (dimImage != null) SetDimAlpha(_restAlpha);
            if (slots == null) return;

            for (int i = 0; i < slots.Length; i++)
            {
                var rt = slots[i];
                if (rt == null) continue;
                rt.localPosition = _finalPos[i];
                rt.localScale = _finalScale[i];
                if (restoreSiblingOrder && _restSibling != null && i < _restSibling.Length)
                    rt.SetSiblingIndex(_restSibling[i]);
            }
        }

        void SetDimAlpha(float alpha)
        {
            if (dimImage == null) return;
            var c = dimImage.color;
            c.a = alpha;
            dimImage.color = c;
        }
    }
}
