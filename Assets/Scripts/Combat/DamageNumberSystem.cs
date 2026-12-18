using System.Collections.Generic;
using UnityEngine;

namespace Overrun
{
    /// <summary>
    /// 命中伤害数字。16x24 像素数字合图（0-9 横排），运行时切成 10 个 Sprite，
    /// 世界空间渲染、对象池复用、集中 Tick，每次命中零分配。
    ///
    /// 时间轴（0.5s）：
    //  0–0.12s  EaseOutBack 放大过冲后回落到设定显示大小；
    ///  0–0.03s 淡入，0.30s 起平滑渐隐；
    ///  全程匀减速上浮 0.85m；出生在敌人上方 1.80m，x 随机 ±0.22m。
    /// 跑分场景不显示（BenchmarkRunner 场景不挂本组件，自然不产生开销）。
    /// </summary>
    public class DamageNumberSystem : MonoBehaviour
    {
        public static DamageNumberSystem I { get; private set; }

        [Header("数据")]
        [SerializeField] Sprite digitSheet;
        [SerializeField] int poolSize = 32;
        [SerializeField] int maxDigits = 4;

        [Header("表现（世界单位，贴图 PPU=16）")]
        [SerializeField] float displayScale = 0.533f;   // 16x24 px -> 0.533 x 0.8 m，1080p 下每 texel 2px
        [SerializeField] float life = 0.5f;
        [SerializeField] float popTime = 0.12f;
        [SerializeField] float fadeStart = 0.30f;
        [SerializeField] float riseHeight = 0.85f;
        [SerializeField] float spawnOffsetY = 1.80f;
        [SerializeField] float jitterX = 0.22f;
        [SerializeField] int sortingOrder = 20;

        const int CellWidth = 16;
        const int CellHeight = 24;
        const float CellWidthUnits = 1f;   // 16 px / PPU 16

        sealed class Number
        {
            public Transform Root;
            public SpriteRenderer[] Digits;
            public Vector3 BasePos;
            public float Age;
            public int Count;
        }

        readonly Sprite[] _digits = new Sprite[10];
        readonly List<Number> _free = new List<Number>(32);
        readonly List<Number> _active = new List<Number>(16);
        int _created;

        void Awake()
        {
            I = this;

            if (digitSheet != null)
            {
                var tex = digitSheet.texture;
                float ppu = digitSheet.pixelsPerUnit;
                for (int d = 0; d < 10; d++)
                {
                    _digits[d] = Sprite.Create(tex, new Rect(d * CellWidth, 0f, CellWidth, CellHeight),
                        new Vector2(0.5f, 0.5f), ppu, 0u, SpriteMeshType.FullRect);
                }
            }
            else
            {
                Debug.LogWarning("[DamageNumber] 未指定数字合图，伤害数字不会显示");
            }
        }

        void OnDestroy()
        {
            if (I == this) I = null;
        }

        /// <summary>在命中敌人上方跳出一个数字。整个流程零托管分配。</summary>
        public void Show(Vector3 enemyPosition, float amount)
        {
            if (digitSheet == null || _digits[0] == null) return;

            int value = Mathf.RoundToInt(amount);
            if (value < 1) value = 1;
            if (value > 9999) value = 9999;

            int count = value >= 1000 ? 4 : value >= 100 ? 3 : value >= 10 ? 2 : 1;
            var num = Take();
            num.Age = 0f;
            num.Count = count;
            num.BasePos = new Vector3(
                enemyPosition.x + Random.Range(-jitterX, jitterX),
                enemyPosition.y + spawnOffsetY,
                enemyPosition.z);
            num.Root.position = num.BasePos;
            num.Root.localScale = Vector3.zero;   // 第一帧不可见，由 LateUpdate 推出弹出曲线

            // 不用 ToString/string.Format：直接按位拆数字，避免每次命中分配字符串
            int rest = value;
            for (int i = count - 1; i >= 0; i--)
            {
                var sr = num.Digits[i];
                sr.sprite = _digits[rest % 10];
                rest /= 10;
                sr.enabled = true;
                sr.color = new Color(1f, 1f, 1f, 0f);
                var t = sr.transform;
                t.localPosition = new Vector3((i - (count - 1) * 0.5f) * 1f, 0f, 0f);
            }
            for (int i = count; i < num.Digits.Length; i++) num.Digits[i].enabled = false;

            num.Root.gameObject.SetActive(true);
            _active.Add(num);
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;   // 暂停时 timeScale=0，数字原地冻结
            if (dt <= 0f) return;

            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var num = _active[i];
                num.Age += dt;
                if (num.Age >= life)
                {
                    num.Root.gameObject.SetActive(false);
                    _active.RemoveAt(i);
                    _free.Add(num);
                    continue;
                }
                Apply(num);
            }
        }

        void Apply(Number num)
        {
            float t = num.Age;
            float u = t / life;
            float p = Mathf.Clamp01(t / popTime);

            float scale = displayScale * EaseOutBack(p);
            float alpha;
            if (t < 0.03f) alpha = t / 0.03f;
            else if (t <= fadeStart) alpha = 1f;
            else alpha = 1f - Smoothstep((t - fadeStart) / (life - fadeStart));

            // 匀减速上浮：起步快、收尾缓
            float rise = riseHeight * (1f - (1f - u) * (1f - u));
            num.Root.position = new Vector3(num.BasePos.x, num.BasePos.y + rise, num.BasePos.z);
            num.Root.localScale = new Vector3(scale, scale, 1f);

            var color = new Color(1f, 1f, 1f, alpha);
            for (int i = 0; i < num.Count; i++) num.Digits[i].color = color;
        }

        static float EaseOutBack(float x)
        {
            const float c1 = 2.2f;
            const float c3 = c1 + 1f;
            float m = x - 1f;
            return 1f + c3 * m * m * m + c1 * m * m;
        }

        static float Smoothstep(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
        }

        Number Take()
        {
            if (_free.Count > 0)
            {
                int last = _free.Count - 1;
                var num = _free[last];
                _free.RemoveAt(last);
                return num;
            }
            if (_created < poolSize) return Create();

            // 池满时复用最早的一个（命中密集时不会无限增长）
            var oldest = _active[0];
            _active.RemoveAt(0);
            return oldest;
        }

        Number Create()
        {
            _created++;
            var go = new GameObject("DamageNumber");
            go.transform.SetParent(transform, false);
            go.SetActive(false);
            var num = new Number { Root = go.transform, Digits = new SpriteRenderer[maxDigits] };

            for (int i = 0; i < maxDigits; i++)
            {
                var digit = new GameObject("Digit");
                digit.transform.SetParent(go.transform, false);
                var sr = digit.AddComponent<SpriteRenderer>();
                sr.sortingOrder = sortingOrder;
                sr.enabled = false;
                num.Digits[i] = sr;
            }
            return num;
        }

        /// <summary>重开/清场时把还在飘的数字立刻收掉。</summary>
        public void ClearAll()
        {
            for (int i = 0; i < _active.Count; i++)
            {
                var num = _active[i];
                num.Root.gameObject.SetActive(false);
                _free.Add(num);
            }
            _active.Clear();
        }
    }
}
