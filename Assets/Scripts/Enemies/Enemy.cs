using UnityEngine;

namespace Overrun
{
    /// <summary>
    /// 敌人。L1：不再有自己的 Update，由 EnemyUpdater 按时间片调用 Tick。
    /// 进出场景时向 EntityRegistry 注册/注销，供索敌直接遍历。
    /// </summary>
    public class Enemy : MonoBehaviour
    {
        public static int Alive;

        /// <summary>当前分离半径，供空间索引决定格子边长（所有敌人共用一份配置）。</summary>
        public static float CurrentSeparationRadius = 0.6f;

        /// <summary>波次难度倍率，由 WaveDirector 在每波开始时设置。</summary>
        public static float RuntimeHpMul = 1f;
        public static float RuntimeSpeedMul = 1f;

        [Header("配置")]
        [SerializeField] EnemyConfig config;

        [Header("属性（运行期工作副本，初始值来自配置）")]
        [SerializeField] float speed = 1.6f;
        [SerializeField] float maxHp = 10f;
        [SerializeField] float touchDps = 12f;

        [SerializeField] float contactRadius = 1.05f;

        [Header("分离力（避免叠在一起）")]
        [SerializeField] float separationRadius = 0.6f;
        [SerializeField] float separationStrength = 2.5f;

        [Header("走路动画（4 帧，共享全局时钟，不挂 Animator）")]
        [SerializeField] Sprite[] walkFrames;

        /// <summary>本敌人所属配置，供刷怪器按类型归还到对应池子。</summary>
        public EnemyConfig Config { get { return config; } }

        /// <summary>在 EntityRegistry 里的下标，尾元素补位时用。</summary>
        public int RegistryIndex { get; set; }
        public int SpawnId { get; private set; }

        /// <summary>时间片编号（0..Buckets-1）。</summary>
        public int Slice { get; set; }

        float _hp;
        Transform _target;
        IEnemyBehavior _behavior;
        SpriteRenderer _sr;
        int _shownFrame = -1;

        public float Hp
        {
            get { return _hp; }
            set { _hp = value; }
        }

        public void ResetState(Vector3 position, int slice)
        {
            SpawnId++;
            ApplyConfig();
            transform.position = position;
            _hp = maxHp * RuntimeHpMul;
            Slice = slice;
            _target = GameManager.I != null && GameManager.I.Player != null
                ? GameManager.I.Player.transform
                : null;
            _shownFrame = -1;
            UpdateWalkFrame();
        }

        static readonly int[] NeighborBuffer = new int[1024];

        void Awake()
        {
            ApplyConfig();
            CurrentSeparationRadius = separationRadius;
            _sr = GetComponent<SpriteRenderer>();
        }

        /// <summary>把配置写进运行期字段；出池时会再调一次，配置改了立刻生效。</summary>
        public void ApplyConfig()
        {
            if (config == null) return;
            speed = config.speed;
            maxHp = config.maxHp;
            touchDps = config.touchDps;
            contactRadius = config.contactRadius;
            separationRadius = config.separationRadius;
            separationStrength = config.separationStrength;
        }

        void OnEnable()
        {
            Alive++;
            EntityRegistry.Register(this);
            _sr = GetComponent<SpriteRenderer>();
            // 行为覆盖点：prefab 上挂了 IEnemyBehavior 实现就由它接管 Tick（缓存一次，避免每帧 GetComponent）
            _behavior = GetComponent<IEnemyBehavior>();
            if (_behavior != null) _behavior.ResetBehavior();
        }

        void OnDisable()
        {
            Alive--;
            EntityRegistry.Unregister(this);
        }

        /// <summary>按共享帧号切图；帧没变就不写 SpriteRenderer，省掉每敌每帧的属性赋值。</summary>
        void UpdateWalkFrame()
        {
            if (_sr == null || walkFrames == null || walkFrames.Length == 0) return;
            int frame = EnemyUpdater.WalkFrame % walkFrames.Length;
            if (frame == _shownFrame) return;
            _shownFrame = frame;
            _sr.sprite = walkFrames[frame];
        }

        public void Tick(float deltaTime)
        {
            UpdateWalkFrame();
            // 行为覆盖：炮击兵等特殊怪接管整个 Tick（静止待机 + 自定义逻辑），跳过追击/接触/分离
            if (_behavior != null && _behavior.Tick(this, deltaTime)) return;
            if (_target == null) return;
            if (GameManager.I != null && GameManager.I.IsOver) return;

            Vector2 to = (Vector2)_target.position - (Vector2)transform.position;
            float dist = to.magnitude;

            if (dist > 0.001f)
                transform.position += (Vector3)(to / dist) * (speed * RuntimeSpeedMul * deltaTime);

            ApplySeparation(deltaTime);

            // 接触判定 = 玩家受击圈 + 敌人受击圈（各自约为视觉身体宽的 80%），圆心用玩家受击圈中心（含偏移）。
            // 旧硬编码 0.55m 与 4.35m 的玩家视觉严重不符（视觉重叠 2m+ 才掉血）。
            Vector2 toHit = (Vector2)GameManager.I.Player.HitCenter - (Vector2)transform.position;
            if (toHit.magnitude < contactRadius + PlayerHitRadius && GameManager.I != null)
                GameManager.I.Player.TakeDamage(touchDps * deltaTime);
        }

        /// <summary>玩家单侧受击圈半径，取自 PlayerController.hitRadius；所有敌人共享同一玩家。</summary>
        static float PlayerHitRadius
        {
            get
            {
                var p = GameManager.I != null ? GameManager.I.Player : null;
                return p != null ? p.HitRadius : 1.05f;
            }
        }

        /// <summary>
        /// L2b 分离：只查空间哈希的 3×3 邻格，候选数量与总敌人数无关。
        /// 相比 L2a 的全体遍历，复杂度从 O(n²) 降到接近 O(n)。
        /// </summary>
        void ApplySeparation(float deltaTime)
        {
            var positions = EnemySnapshot.Positions;
            Vector2 pos = transform.position;
            Vector2 push = Vector2.zero;
            float r2 = separationRadius * separationRadius;

            int count = SpatialHash.Query(pos, separationRadius, NeighborBuffer);
            for (int k = 0; k < count; k++)
            {
                Vector2 diff = pos - positions[NeighborBuffer[k]];
                float d2 = diff.sqrMagnitude;
                if (d2 > 0.0001f && d2 < r2)
                {
                    float d = Mathf.Sqrt(d2);
                    push += diff / d * (1f - d / separationRadius);
                }
            }

            if (push.sqrMagnitude > 0.0001f)
            {
                push = Vector2.ClampMagnitude(push, 1f);
                transform.position += (Vector3)(push * (separationStrength * deltaTime));
            }
        }

        public void TakeDamage(float damage)
        {
            if (!gameObject.activeInHierarchy) return;
            if (_hp <= 0f) return;

            _hp -= damage;
            if (DamageNumberSystem.I != null) DamageNumberSystem.I.Show(transform.position, damage);
            if (_hp <= 0f) Die();
        }

        void Die()
        {
            if (GameManager.I != null) GameManager.I.AddKill();
            if (SfxSystem.I != null) SfxSystem.I.PlayKill();

            if (EnemySpawner.Current != null) EnemySpawner.Current.Release(this);
            else gameObject.SetActive(false);
        }
    }
}
