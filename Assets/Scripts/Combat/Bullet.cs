using UnityEngine;

namespace Overrun
{
    /// <summary>
    /// 子弹。锁定出生时的目标，直线飞行，命中或超时归还对象池。
    /// L1：不再自己 Destroy，避免每次开火都实例化 + 销毁。
    /// </summary>
    public class Bullet : MonoBehaviour
    {
        // 命中半径（米）。同时作为横向窗口：偏离弹道超过这个距离不算命中。
        // 2026-12-24：子弹贴图放大到 2×（prefab scale 1.10，视觉高 1.10m），判定同步放大，
        // 与视觉半径（0.55m）保持"判定略大于视觉"的对齐口径。
        const float HitRadius = 0.65f;

        Enemy _target;
        int _targetSpawnId;
        AutoWeapon _pool;
        float _damage;
        float _speed;
        float _life;
        Vector2 _dir;

        public void Setup(Enemy target, float damage, float speed, AutoWeapon pool)
        {
            _target = target;
            _targetSpawnId = target != null ? target.SpawnId : int.MinValue;
            _damage = damage;
            _speed = speed;
            _pool = pool;
            _life = 2f;
            _dir = target != null
                ? ((Vector2)(target.transform.position - transform.position)).normalized
                : Vector2.up;
            // 精灵默认朝上（+Y），旋转到飞行方向；只设一次，飞行中方向不变
            transform.rotation = Quaternion.Euler(0f, 0f,
                Mathf.Atan2(_dir.y, _dir.x) * Mathf.Rad2Deg - 90f);
        }

        void Update()
        {
            _life -= Time.deltaTime;
            if (_life <= 0f)
            {
                Return();
                return;
            }

            if (_target == null
                || !_target.gameObject.activeInHierarchy
                || _target.SpawnId != _targetSpawnId
                || _target.Hp <= 0f)
            {
                Return();
                return;
            }

            Vector2 from = transform.position;
            float step = _speed * Time.deltaTime;
            Vector2 to = (Vector2)_target.transform.position - from;
            transform.position += (Vector3)_dir * step;

            // 扫掠判定：目标到本帧弹道线段的垂距 <= 命中半径，且投影落在「本帧位移 + 半径」窗口内。
            // 原实现用 Dot(to,_dir)<0，只要越过弹道延长线就算命中，横穿几米外也中，属于假阳性。
            float along = Vector2.Dot(to, _dir);
            float cross = to.x * _dir.y - to.y * _dir.x;   // 有符号垂距，取绝对值
            if (Mathf.Abs(cross) <= HitRadius && along >= -HitRadius && along <= step + HitRadius)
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
