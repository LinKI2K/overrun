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

        /// <summary>跑分时打开，避免玩家中途死亡导致采样中断。</summary>
        public bool Invincible;

        float _initialSpeed;
        bool _moving = true;
        bool _facingRight = true;

        void Awake()
        {
            _initialSpeed = speed;
            Hp = maxHp;
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (spriteRenderer == null)
                spriteRenderer = visual != null ? visual.GetComponent<SpriteRenderer>() : GetComponentInChildren<SpriteRenderer>();
            SetMoving(false);
            SetFacing(1f);
        }

        void Update()
        {
            if (GameManager.I != null && GameManager.I.IsOver)
            {
                SetMoving(false);
                return;
            }

            var input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (input.sqrMagnitude > 1f) input.Normalize();

            var p = transform.position + (Vector3)(input * speed * Time.deltaTime);
            p.x = Mathf.Clamp(p.x, -arenaHalfSize.x + edgePadding, arenaHalfSize.x - edgePadding);
            p.y = Mathf.Clamp(p.y, -arenaHalfSize.y + edgePadding, arenaHalfSize.y - edgePadding);
            transform.position = p;

            SetMoving(input.sqrMagnitude > 0.001f);
            if (Mathf.Abs(input.x) > 0.01f) SetFacing(input.x);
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
            if (Invincible) return;
            if (GameManager.I != null && GameManager.I.IsOver) return;

            Hp -= dmg;
            if (Hp <= 0f)
            {
                Hp = 0f;
                if (GameManager.I != null) GameManager.I.GameOver();
            }
        }

        public void ResetPlayer()
        {
            ResetRuntimeModifiers();
            SetMoving(false);
            SetFacing(1f);
        }

        void SetMoving(bool moving)
        {
            if (_moving == moving) return;
            _moving = moving;
            if (animator != null) animator.SetBool(IsMovingHash, moving);
            // walk 切图 pivot 在中心、idle 在底部，形态切换时图像会相对节点下沉半格。
            // 只偏移渲染节点，Player 的真实坐标与碰撞/发射点都不受影响。
            if (visual != null)
                visual.localPosition = new Vector3(0f, moving ? walkPivotOffset : 0f, 0f);
        }

        /// <summary>还原场景中设定的初始属性，并清除上一局补给卡的加成。</summary>
        public void ResetRuntimeModifiers()
        {
            speed = _initialSpeed;
            Hp = maxHp;
            transform.position = Vector3.zero;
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
