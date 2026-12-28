using System.Collections.Generic;
using UnityEngine;

namespace Overrun
{
    /// <summary>
    /// 空袭表现系统（炮击兵的弹道层）：预警环+光墙 → 炮弹下落+弹影 → 爆炸判定。
    /// 一次空袭是一个三阶段状态机：Telegraph(预警) → Falling(下落) → Blast(爆炸)，Done 后整体复用。
    /// 渲染节点全部预分配池化，集中 Update 驱动，运行期零分配。
    /// 爆炸判定为解析式点到点（dist ≤ radius，不叠玩家受击圈）；翻滚无敌帧经 PlayerController.TakeDamage 自动豁免。
    /// 场景挂本节点；Benchmark 跑分场景不挂，不进跑分路径。
    /// </summary>
    public class AirStrikeSystem : MonoBehaviour
    {
        public static AirStrikeSystem I { get; private set; }

        [Header("贴图（单排 sheet 或单张）")]
        [SerializeField] Sprite warningSheet;    // 灼烧环 384x64，6 帧
        [SerializeField] Sprite lightWall;       // 光墙 128x24
        [SerializeField] Sprite shadowSprite;    // 弹影 12x6
        [SerializeField] Sprite shellSprite;     // 炮弹 16x24
        [SerializeField] Sprite blastSheet;      // 爆炸 576x96，6 帧

        [Header("时序")]
        [SerializeField] float telegraphTime = 0.9f;
        [SerializeField] float fallTime = 0.35f;
        [SerializeField] float blastTime = 0.30f;
        [Tooltip("爆炸判定半径（米）。预警圈、光墙、爆炸特效均按 2.8m 基准等比缩放。")]
        [SerializeField] float radius = 2.8f;
        const float BaseRadius = 2.8f;
        float VisualScale => radius / BaseRadius;
        [SerializeField] float fallHeight = 6f;
        [SerializeField] int warningFps = 10;

        [Header("池容量（同屏并发空袭上限）")]
        [SerializeField] int capacity = 4;

        enum Phase { Telegraph, Falling, Blast, Done }

        /// <summary>一次空袭的状态机实例；Done 后整体复用。</summary>
        class Strike
        {
            public Phase phase = Phase.Done;
            public Vector3 target;              // 落点 = 判定圆心
            public Vector3 fallStart;           // 弹的水平起点（落点 + 偏移）
            public float damage;
            public float timer;

            public Transform ringTr, wallTr, shadowTr, shellTr, blastTr;
            public SpriteRenderer ringSr, wallSr, shadowSr, shellSr, blastSr;
        }

        readonly List<Strike> _strikes = new List<Strike>();
        Sprite[] _ringFrames;
        Sprite[] _blastFrames;
        float _frameDur = 0.1f;

        void Awake()
        {
            I = this;
            _ringFrames = Slice(warningSheet, 6);
            _blastFrames = Slice(blastSheet, 6);
            if (warningSheet != null) _frameDur = 1f / Mathf.Max(1, warningFps);
            for (int i = 0; i < capacity; i++) _strikes.Add(BuildStrike());
            for (int i = 0; i < _strikes.Count; i++) Sleep(_strikes[i]);
        }

        void OnDestroy()
        {
            if (I == this) I = null;
        }

        /// <summary>横向 sheet 切帧（与 DamageNumberSystem 同款做法，不走 Multiple 导入）。</summary>
        static Sprite[] Slice(Sprite sheet, int count)
        {
            if (sheet == null || sheet.texture == null) return new Sprite[count];
            var tex = sheet.texture;
            float frameW = tex.width / count;
            var frames = new Sprite[count];
            for (int i = 0; i < count; i++)
                frames[i] = Sprite.Create(tex, new Rect(i * frameW, 0, frameW, tex.height),
                    new Vector2(0.5f, 0.5f), 16f, 0u, SpriteMeshType.FullRect);
            return frames;
        }

        /// <summary>建一个池条目的全部渲染节点（inactive 等待复用）。</summary>
        Strike BuildStrike()
        {
            var s = new Strike();
            var root = new GameObject("AirStrike");
            root.transform.SetParent(transform, false);

            // 环（贴地）与光墙（圈后缘立起）同属预警对，随 radius 相对 2.8m 基准等比缩放
            float vs = VisualScale;
            s.ringTr = NewRenderer(root.transform, "Ring", 16, 1.4f * vs);
            s.ringSr = s.ringTr.GetComponent<SpriteRenderer>();
            s.wallTr = NewRenderer(root.transform, "Wall", 17, new Vector3(0.7f * vs, 0.8f * vs, 1f));
            s.wallSr = s.wallTr.GetComponent<SpriteRenderer>();
            if (lightWall != null) s.wallSr.sprite = lightWall;

            // 弹影 / 弹体 / 爆炸各自独立节点（位置互不相同）
            var shadowGo = new GameObject("ShellShadow");
            shadowGo.transform.SetParent(transform, false);
            s.shadowTr = shadowGo.transform;
            s.shadowSr = shadowGo.AddComponent<SpriteRenderer>();
            if (shadowSprite != null) s.shadowSr.sprite = shadowSprite;
            s.shadowSr.sortingOrder = 18;

            var shellGo = new GameObject("Shell");
            shellGo.transform.SetParent(transform, false);
            s.shellTr = shellGo.transform;
            s.shellSr = shellGo.AddComponent<SpriteRenderer>();
            if (shellSprite != null) s.shellSr.sprite = shellSprite;
            s.shellSr.sortingOrder = 19;

            var blastGo = new GameObject("Blast");
            blastGo.transform.SetParent(transform, false);
            s.blastTr = blastGo.transform;
            s.blastSr = blastGo.AddComponent<SpriteRenderer>();
            s.blastSr.sortingOrder = 20;

            return s;
        }

        /// <summary>带 SpriteRenderer 的子节点。scale 传标量则三轴同值，传向量则按需压缩。</summary>
        Transform NewRenderer(Transform parent, string name, int order, object scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = order;
            go.transform.localScale = scale is Vector3 v ? v : Vector3.one * (float)scale;
            return go.transform;
        }

        /// <summary>发起一次空袭。由炮击兵的行为 Tick 调用；池满则丢弃本次。</summary>
        public void SpawnStrike(Vector3 target, float damage)
        {
            for (int i = 0; i < _strikes.Count; i++)
            {
                var s = _strikes[i];
                if (s.phase != Phase.Done) continue;

                s.phase = Phase.Telegraph;
                s.target = target;
                s.damage = damage;
                s.timer = 0f;
                // 弹的水平起点：落点向右上方偏移约一个半径，下落时影子从偏移点滑向圈心
                s.fallStart = target + new Vector3(radius * 0.9f, radius * 0.6f, 0f);

                s.ringTr.position = target;
                s.wallTr.position = target + new Vector3(0f, 0.06f, 0f);   // 底边压进环上缘
                s.ringTr.gameObject.SetActive(true);
                s.wallTr.gameObject.SetActive(true);
                if (_ringFrames.Length > 0) s.ringSr.sprite = _ringFrames[0];
                if (SfxSystem.I != null) SfxSystem.I.PlayMortarWarn();
                return;
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;   // timeScale=0 暂停时全部冻结

            for (int i = 0; i < _strikes.Count; i++)
            {
                switch (_strikes[i].phase)
                {
                    case Phase.Telegraph: TickTelegraph(_strikes[i], dt); break;
                    case Phase.Falling:   TickFalling(_strikes[i], dt);   break;
                    case Phase.Blast:     TickBlast(_strikes[i], dt);     break;
                }
            }
        }

        void TickTelegraph(Strike s, float dt)
        {
            s.timer += dt;
            // 环按 fps 循环切帧；光墙缓慢脉动
            if (_ringFrames.Length > 0)
                s.ringSr.sprite = _ringFrames[Mathf.FloorToInt(s.timer / _frameDur) % _ringFrames.Length];
            float pulse = 0.75f + 0.25f * Mathf.Sin(s.timer * Mathf.PI * 2f / 0.6f);
            // 最后 0.3s 光墙高频闪烁——「即将命中」的信号
            float alpha = s.timer >= telegraphTime - 0.3f
                ? 0.6f + 0.4f * Mathf.Sin(s.timer * 40f)
                : pulse;
            s.wallSr.color = new Color(1f, 1f, 1f, alpha);

            if (s.timer < telegraphTime) return;
            s.phase = Phase.Falling;
            s.timer = 0f;
            s.ringTr.gameObject.SetActive(false);
            s.wallTr.gameObject.SetActive(false);
            s.shadowTr.gameObject.SetActive(true);
            s.shellTr.gameObject.SetActive(true);
        }

        void TickFalling(Strike s, float dt)
        {
            s.timer += dt;
            float prog = Mathf.Clamp01(s.timer / fallTime);
            float eased = prog * prog * prog;   // 三次方缓动 = 重力加速下落

            Vector3 ground = Vector3.Lerp(s.fallStart, s.target, eased);
            float alt = (1f - eased) * fallHeight;

            // 影子：跟随弹的水平投影；越接近落地越大越深
            s.shadowTr.position = ground;
            s.shadowTr.localScale = Vector3.one * (0.9f + prog * 0.9f);
            s.shadowSr.color = new Color(1f, 1f, 1f, 0.5f + prog * 0.5f);

            // 弹体：影子位置 + 高度偏移；高度越高视觉越大（近大远小的反向夸张）
            s.shellTr.position = ground + new Vector3(0f, alt, 0f);
            s.shellTr.localScale = Vector3.one * (0.85f + (1f - eased) * 0.45f);

            if (prog < 1f) return;

            // 爆炸瞬间一次性判定：点到点距离；翻滚无敌帧经 TakeDamage 自动豁免
            s.phase = Phase.Blast;
            s.timer = 0f;
            s.shadowTr.gameObject.SetActive(false);
            s.shellTr.gameObject.SetActive(false);
            s.blastTr.position = s.target;
            s.blastTr.localScale = Vector3.one * (0.95f * VisualScale);
            s.blastSr.color = Color.white;
            s.blastTr.gameObject.SetActive(true);
            if (_blastFrames.Length > 0) s.blastSr.sprite = _blastFrames[0];
            CameraFollow.AddShake(0.15f, 0.22f);
            if (SfxSystem.I != null) SfxSystem.I.PlayMortarBlast();

            var player = GameManager.I != null ? GameManager.I.Player : null;
            if (player != null && (player.HitCenter - (Vector2)s.target).magnitude <= radius)
                player.TakeDamage(s.damage);
        }

        void TickBlast(Strike s, float dt)
        {
            s.timer += dt;
            float u = Mathf.Clamp01(s.timer / Mathf.Max(0.01f, blastTime));
            if (_blastFrames.Length > 0)
            {
                int frame = Mathf.Min(_blastFrames.Length - 1,
                    Mathf.FloorToInt(u * _blastFrames.Length));
                s.blastSr.sprite = _blastFrames[frame];
            }
            // 轻微扩张（0.95 -> 1.15）+ 末段淡出，整体随 radius 相对 2.8m 基准等比缩放
            s.blastTr.localScale = Vector3.one * (Mathf.Lerp(0.95f, 1.15f, u) * VisualScale);
            float a = u < 0.65f ? 1f : 1f - (u - 0.65f) / 0.35f;
            s.blastSr.color = new Color(1f, 1f, 1f, a);
            if (s.timer >= blastTime)
            {
                s.phase = Phase.Done;
                s.blastSr.color = Color.white;
                s.blastTr.gameObject.SetActive(false);
            }
        }

        void Sleep(Strike s)
        {
            s.phase = Phase.Done;
            s.ringTr.gameObject.SetActive(false);
            s.wallTr.gameObject.SetActive(false);
            s.shadowTr.gameObject.SetActive(false);
            s.shellTr.gameObject.SetActive(false);
            s.blastTr.gameObject.SetActive(false);
        }

        /// <summary>重开/清场：立即收掉所有在飞的空袭。</summary>
        public void ClearAll()
        {
            for (int i = 0; i < _strikes.Count; i++) Sleep(_strikes[i]);
        }
    }
}
