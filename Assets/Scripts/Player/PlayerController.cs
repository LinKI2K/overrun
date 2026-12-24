using UnityEngine;

namespace Overrun
{
    /// <summary>
    /// 只负责走位与承伤。L0 阶段不做冲刺、不做闪避。
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        [Header("属性")]
        [SerializeField] float maxHp = 100f;
        [SerializeField] float speed = 5.2f;

        [Header("受击圈")]
        [Tooltip("玩家单侧受击圈半径（米）。视觉身体宽约 2.65m（贴图 96 帧内身体占 61%），取其 80% 收缩；敌人接触判定 = 本值 + 敌人 contactRadius。")]
        [SerializeField] float hitRadius = 1.05f;
        [Tooltip("受击圈圆心相对根节点的偏移（米）。判定与视觉身体不同心时在这里挪，Inspector 直接改。")]
        [SerializeField] Vector2 hitOffset = Vector2.zero;

        [Header("受击反馈")]
        [SerializeField] float feedbackCooldown = 0.35f;

        [Header("翻滚")]
        [SerializeField] PlayerRoll roll;

        [Header("活动范围（半宽 / 半高，米）")]
        [SerializeField] Vector2 arenaHalfSize = new Vector2(16f, 9f);
        [SerializeField] float edgePadding = 0.6f;

        [Header("动画")]
        [SerializeField] Animator animator;
        // idle 切图 pivot 在底部、walk 在中心，切换时靠该节点上移半格抵消锚点差异。
        [SerializeField] Transform visual;
        [SerializeField] float walkPivotOffset = 0.48f;
        [SerializeField] SpriteRenderer spriteRenderer;

        static readonly int IsMovingHash = Animator.StringToHash("IsMoving");

        public float MaxHp => maxHp;
        public float Hp { get; private set; }
        public float Speed => speed;
        /// <summary>玩家单侧受击圈半径，敌人接触判定 = 玩家圈 + 敌人圈。</summary>
        public float HitRadius => hitRadius;
        /// <summary>受击圈圆心（根节点 + 偏移），供接触判定 / 爆炸判定 / Gizmos 使用。</summary>
        public Vector2 HitCenter => (Vector2)transform.position + hitOffset;
        /// <summary>本帧原始移动输入（未归一化，供翻滚决定方向）。</summary>
        public Vector2 MoveInput { get; private set; }
        /// <summary>当前水平朝向，供无输入时翻滚使用。</summary>
        public Vector2 FacingDir { get { return _facingRight ? Vector2.right : Vector2.left; } }
        /// <summary>翻滚无敌帧，供 TakeDamage 与 Hazard 查询。</summary>
        public bool IsRollInvincible { get { return roll != null && roll.IsInvincible; } }

        /// <summary>跑分时打开，避免玩家中途死亡导致采样中断。</summary>
        public bool Invincible;

        float _initialSpeed;
        float _feedbackTimer;
        bool _moving = true;
        bool _facingRight = true;

        void Awake()
        {
            _initialSpeed = speed;
            Hp = maxHp;
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (roll == null) roll = GetComponent<PlayerRoll>();
            if (spriteRenderer == null)
                spriteRenderer = visual != null ? visual.GetComponent<SpriteRenderer>() : GetComponentInChildren<SpriteRenderer>();
            SetMoving(false);
            SetFacing(1f);
        }

        void Update()
        {
            if (_feedbackTimer > 0f) _feedbackTimer -= Time.deltaTime;

            if (GameManager.I != null && GameManager.I.IsOver)
            {
                SetMoving(false);
                return;
            }

            var input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (input.sqrMagnitude > 1f) input.Normalize();
            MoveInput = input;

            // 翻滚位移由 PlayerRoll 驱动，这里不再叠加普通移动
            if (roll != null && roll.IsRolling) return;

            transform.position = ClampToArena(transform.position + (Vector3)(input * speed * Time.deltaTime));

            SetMoving(input.sqrMagnitude > 0.001f);
            if (Mathf.Abs(input.x) > 0.01f) SetFacing(input.x);
        }

        /// <summary>把位置限制在竞技场安全范围内，翻滚与普通移动共用。</summary>
        public Vector3 ClampToArena(Vector3 p)
        {
            p.x = Mathf.Clamp(p.x, -arenaHalfSize.x + edgePadding, arenaHalfSize.x - edgePadding);
            p.y = Mathf.Clamp(p.y, -arenaHalfSize.y + edgePadding, arenaHalfSize.y - edgePadding);
            return p;
        }

        /// <summary>翻滚起手时由 PlayerRoll 调用：视觉居中并对齐朝向。</summary>
        internal void NotifyRollStarted(Vector2 dir)
        {
            SetMoving(true);
            if (Mathf.Abs(dir.x) > 0.01f) SetFacing(dir.x);
        }

        /// <summary>按水平输入翻转渲染节点，纯上下移动保持当前朝向。</summary>
        void SetFacing(float horizontal)
        {
            bool right = horizontal >= 0f;
            if (_facingRight == right) return;
            _facingRight = right;
            if (spriteRenderer != null) spriteRenderer.flipX = !right;
        }

        public void TakeDamage(float dmg)
        {
            if (Invincible || IsRollInvincible) return;
            if (GameManager.I != null && GameManager.I.IsOver) return;

            Hp -= dmg;
            // touchDps 是每帧持续扣血，反馈按冷却节流，避免每帧播音效和闪屏
            if (_feedbackTimer <= 0f)
            {
                _feedbackTimer = feedbackCooldown;
                if (HitFeedbackSystem.I != null) HitFeedbackSystem.I.Trigger();
            }
            if (Hp <= 0f)
            {
                Hp = 0f;
                if (GameManager.I != null) GameManager.I.GameOver();
            }
        }

        public void ResetPlayer()
        {
            ResetRuntimeModifiers();
            MoveInput = Vector2.zero;
            SetMoving(false);
            SetFacing(1f);
        }

        void SetMoving(bool moving)
        {
            if (_moving == moving) return;
            _moving = moving;
            if (animator != null) animator.SetBool(IsMovingHash, moving);
            // 新像素图 idle/walk 的切图 pivot 都在中心、脚底位置一致，无需按状态补偿；
            // 统一抬升渲染节点保持 walk 原本的视觉高度，Player 真实坐标/碰撞/发射点不受影响。
            if (visual != null)
                visual.localPosition = new Vector3(0f, walkPivotOffset, 0f);
        }

        /// <summary>还原场景中设定的初始属性，并清除上一局补给卡的加成。</summary>
        public void ResetRuntimeModifiers()
        {
            speed = _initialSpeed;
            Hp = maxHp;
            _feedbackTimer = 0f;
            transform.position = Vector3.zero;
            if (roll != null) roll.ResetRoll();
            if (HitFeedbackSystem.I != null) HitFeedbackSystem.I.ClearAll();
        }

        // —— 战前补给卡的接口 ——
        public void MultiplyMoveSpeed(float mul) { speed *= Mathf.Max(0f, mul); }

        public void Heal(float percent)
        {
            if (percent <= 0f) return;
            Hp = Mathf.Min(maxHp, Hp + maxHp * percent);
        }
    }
}
