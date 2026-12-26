using UnityEngine;

namespace Overrun
{
    /// <summary>
    /// 独立翻滚组件：3m / 0.18s 位移，0.25s 无敌帧，0.9s 冷却（从起手计）。
    /// 无敌帧与跑分用的 PlayerController.Invincible 分离：
    /// TakeDamage 与后续 Hazard 查询 IsInvincible，不污染跑分口径。
    /// 不引入 Collider / Rigidbody，翻滚期间由本组件写位置，场地边界复用 PlayerController.ClampToArena。
    /// </summary>
    public class PlayerRoll : MonoBehaviour
    {
        [Header("翻滚参数")]
        [SerializeField] float rollDistance = 3f;
        [SerializeField] float rollDuration = 0.18f;
        [SerializeField] float invincibleTime = 0.25f;
        [SerializeField] float cooldown = 0.9f;
        [SerializeField] KeyCode rollKey = KeyCode.Space;

        [Header("引用")]
        [SerializeField] PlayerController player;

        float _elapsed;       // 当前翻滚已进行时间
        float _invLeft;       // 无敌帧剩余
        float _cdLeft;        // 冷却剩余
        bool _rolling;
        Vector3 _start;
        Vector3 _delta;

        /// <summary>是否处于位移阶段。</summary>
        public bool IsRolling { get { return _rolling; } }
        /// <summary>是否处于翻滚无敌帧（含 0.18s 位移 + 0.07s 收尾），供 TakeDamage / Hazard 查询。</summary>
        public bool IsInvincible { get { return _invLeft > 0f; } }
        public bool CanRoll { get { return !_rolling && _cdLeft <= 0f; } }
        /// <summary>1 = 刚起手，0 = 冷却结束，供 UI 冷却条使用。</summary>
        public float CooldownRatio { get { return cooldown > 0f ? Mathf.Clamp01(_cdLeft / cooldown) : 0f; } }

        void Awake()
        {
            if (player == null) player = GetComponent<PlayerController>();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;   // timeScale=0 暂停时原地冻结

            if (_invLeft > 0f) _invLeft = Mathf.Max(0f, _invLeft - dt);
            if (_cdLeft > 0f) _cdLeft = Mathf.Max(0f, _cdLeft - dt);

            if (GameManager.I != null && GameManager.I.IsOver)
            {
                _rolling = false;
                return;
            }

            bool pressed = Input.GetKeyDown(rollKey) || Input.GetKeyDown(KeyCode.LeftShift);
            if (!_rolling && CanRoll && pressed)
                TryRoll();

            if (_rolling)
                TickRoll(dt);
        }

        /// <summary>优先按当前 WASD 输入方向翻滚；无输入时按角色当前水平朝向。</summary>
        public bool TryRoll()
        {
            if (!CanRoll || (GameManager.I != null && GameManager.I.IsOver)) return false;

            Vector2 dir = player != null ? player.MoveInput : Vector2.zero;
            if (dir.sqrMagnitude < 0.0001f)
                dir = player != null ? player.FacingDir : Vector2.right;
            dir.Normalize();

            _start = transform.position;
            _delta = new Vector3(dir.x, dir.y, 0f) * rollDistance;
            _elapsed = 0f;
            _invLeft = invincibleTime;
            _cdLeft = cooldown;
            _rolling = true;

            if (player != null) player.NotifyRollStarted(dir);
            if (SfxSystem.I != null) SfxSystem.I.PlayRoll();
            return true;
        }

        void TickRoll(float dt)
        {
            _elapsed += dt;
            float u = rollDuration > 0f ? Mathf.Clamp01(_elapsed / rollDuration) : 1f;
            float eased = 1f - (1f - u) * (1f - u);   // 起步快、收尾缓，落点精确等于 rollDistance
            Vector3 p = _start + _delta * eased;
            transform.position = player != null ? player.ClampToArena(p) : p;
            if (u >= 1f) _rolling = false;
        }

        /// <summary>重开时清空翻滚、无敌帧与冷却。</summary>
        public void ResetRoll()
        {
            _rolling = false;
            _elapsed = 0f;
            _invLeft = 0f;
            _cdLeft = 0f;
            _start = Vector3.zero;
            _delta = Vector3.zero;
        }
    }
}
