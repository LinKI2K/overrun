using UnityEngine;

namespace Overrun
{
    /// <summary>
    /// 子弹。L0 阶段锁定出生时的目标，直线飞行，命中或超时销毁。
    /// </summary>
    public class Bullet : MonoBehaviour
    {
        Enemy _target;
        float _damage;
        float _speed;
        float _life = 2f;
        Vector2 _dir;

        public void Setup(Enemy target, float damage, float speed)
        {
            _target = target;
            _damage = damage;
            _speed = speed;
            _dir = target != null
                ? ((Vector2)(target.transform.position - transform.position)).normalized
                : Vector2.up;
        }

        void Update()
        {
            _life -= Time.deltaTime;
            if (_life <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            if (_target == null)
            {
                Destroy(gameObject);
                return;
            }

            Vector2 to = (Vector2)_target.transform.position - (Vector2)transform.position;
            transform.position += (Vector3)_dir * (_speed * Time.deltaTime);

            if (to.magnitude < 0.45f || Vector2.Dot(to, _dir) < 0f)
            {
                _target.TakeDamage(_damage);
                Destroy(gameObject);
            }
        }
    }
}
