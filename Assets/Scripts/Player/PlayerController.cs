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

        static readonly int IsMovingHash = Animator.StringToHash("IsMoving");

        public float MaxHp => maxHp;
        public float Hp { get; private set; }
        public float Speed => speed;

        /// <summary>跑分时打开，避免玩家中途死亡导致采样中断。</summary>
        public bool Invincible;

        float _initialSpeed;
        bool _moving = true;

        void Awake()
        {
            _initialSpeed = speed;
            Hp = maxHp;
            if (animator == null) animator = GetComponent<Animator>();
            SetMoving(false);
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
        }

        void SetMoving(bool moving)
        {
            if (_moving == moving) return;
            _moving = moving;
            if (animator != null) animator.SetBool(IsMovingHash, moving);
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
