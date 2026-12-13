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

            if (dist < 0.55f && GameManager.I != null)
                GameManager.I.Player.TakeDamage(touchDps * deltaTime);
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
