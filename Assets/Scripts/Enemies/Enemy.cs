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

        [Header("属性")]
        [SerializeField] float speed = 1.6f;
        [SerializeField] float maxHp = 10f;
        [SerializeField] float touchDps = 12f;

        [Header("分离力（避免叠在一起）")]
        [SerializeField] float separationRadius = 0.6f;
        [SerializeField] float separationStrength = 2.5f;

        /// <summary>在 EntityRegistry 里的下标，尾元素补位时用。</summary>
        public int RegistryIndex { get; set; }

        /// <summary>时间片编号（0..Buckets-1）。</summary>
        public int Slice { get; set; }

        float _hp;
        Transform _target;

        public float Hp
        {
            get { return _hp; }
            set { _hp = value; }
        }

        public void ResetState(Vector3 position, int slice)
        {
            transform.position = position;
            _hp = maxHp;
            Slice = slice;
            _target = GameManager.I != null && GameManager.I.Player != null
                ? GameManager.I.Player.transform
                : null;
        }

        void OnEnable()
        {
            Alive++;
            EntityRegistry.Register(this);
        }

        void OnDisable()
        {
            Alive--;
            EntityRegistry.Unregister(this);
        }

        public void Tick(float deltaTime)
        {
            if (_target == null) return;
            if (GameManager.I != null && GameManager.I.IsOver) return;

            Vector2 to = (Vector2)_target.position - (Vector2)transform.position;
            float dist = to.magnitude;

            if (dist > 0.001f)
                transform.position += (Vector3)(to / dist) * (speed * deltaTime);

            ApplySeparation(deltaTime);

            if (dist < 0.55f && GameManager.I != null)
                GameManager.I.Player.TakeDamage(touchDps * deltaTime);
        }

        /// <summary>
        /// L2a 朴素分离：每个敌人遍历全体敌人算一次间距，O(n²)。
        /// 读的是 EnemySnapshot 的缓存位置，避免 Transform 原生调用盖掉算法本身的代价。
        /// </summary>
        void ApplySeparation(float deltaTime)
        {
            var positions = EnemySnapshot.Positions;
            int count = EnemySnapshot.Count;
            Vector2 pos = transform.position;
            Vector2 push = Vector2.zero;
            float r2 = separationRadius * separationRadius;

            for (int i = 0; i < count; i++)
            {
                Vector2 diff = pos - positions[i];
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
            _hp -= damage;
            if (_hp <= 0f) Die();
        }

        void Die()
        {
            if (GameManager.I != null) GameManager.I.AddKill();

            if (EnemySpawner.Current != null) EnemySpawner.Current.Release(this);
            else gameObject.SetActive(false);
        }
    }
}
