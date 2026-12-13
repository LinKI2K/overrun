using UnityEngine;

namespace Overrun
{
    /// <summary>
    /// 敌人。L0 朴素实现：每个敌人各自一个 Update，逐帧朝玩家移动并做接触判定。
    /// </summary>
    public class Enemy : MonoBehaviour
    {
        public static int Alive;

        public float Speed = 1.6f;
        public float Hp = 10f;
        public float TouchDps = 12f;

        Transform _target;

        void OnEnable()
        {
            Alive++;
        }

        void OnDisable()
        {
            Alive--;
        }

        void Start()
        {
            if (GameManager.I != null && GameManager.I.Player != null)
                _target = GameManager.I.Player.transform;
        }

        void Update()
        {
            if (_target == null) return;
            if (GameManager.I != null && GameManager.I.IsOver) return;

            Vector2 to = (Vector2)_target.position - (Vector2)transform.position;
            float dist = to.magnitude;

            if (dist > 0.001f)
                transform.position += (Vector3)(to / dist) * (Speed * Time.deltaTime);

            if (dist < 0.55f && GameManager.I != null)
                GameManager.I.Player.TakeDamage(TouchDps * Time.deltaTime);
        }

        public void TakeDamage(float dmg)
        {
            Hp -= dmg;
            if (Hp <= 0f) Die();
        }

        void Die()
        {
            if (GameManager.I != null) GameManager.I.AddKill();
            Destroy(gameObject);
        }
    }
}
