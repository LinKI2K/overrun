using UnityEngine;

namespace Overrun
{
    /// <summary>
    /// 子弹。锁定出生时的目标，直线飞行，命中或超时归还对象池。
    /// L1：不再自己 Destroy，避免每次开火都实例化 + 销毁。
    /// </summary>
    public class Bullet : MonoBehaviour
    {
        Enemy _target;
        AutoWeapon _pool;
        float _damage;
        float _speed;
        float _life;
        Vector2 _dir;

        public void Setup(Enemy target, float damage, float speed, AutoWeapon pool)
        {
            _target = target;
            _damage = damage;
            _speed = speed;
            _pool = pool;
            _life = 2f;
            _dir = target != null
                ? ((Vector2)(target.transform.position - transform.position)).normalized
                : Vector2.up;
        }

        void Update()
        {
            _life -= Time.deltaTime;
            if (_life <= 0f)
            {
                Return();
                return;
            }

            if (_target == null)
            {
                Return();
                return;
            }

            Vector2 to = (Vector2)_target.transform.position - (Vector2)transform.position;
            transform.position += (Vector3)_dir * (_speed * Time.deltaTime);

            if (to.magnitude < 0.45f || Vector2.Dot(to, _dir) < 0f)
            {
                _target.TakeDamage(_damage);
                Return();
            }
        }

        void Return()
        {
            if (_pool != null) _pool.Release(this);
            else gameObject.SetActive(false);
        }
    }
}
