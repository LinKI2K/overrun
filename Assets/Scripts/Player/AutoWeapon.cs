using UnityEngine;

namespace Overrun
{
    /// <summary>
    /// 自动索敌开火。
    /// L0 故意保留朴素实现：每次开火都 FindObjectsOfType 全量扫描并分配数组。
    /// 子弹从场景里挂好的预制体实例化，不做池化。
    /// 这些「毛病」是后面四级优化的对照基线，别提前改。
    /// </summary>
    public class AutoWeapon : MonoBehaviour
    {
        [Header("弹药")]
        [SerializeField] GameObject bulletPrefab;
        [SerializeField] Transform muzzle;

        [Header("参数")]
        [SerializeField] float range = 7f;
        [SerializeField] float interval = 0.12f;
        [SerializeField] float bulletDamage = 6f;
        [SerializeField] float bulletSpeed = 14f;

        float _timer;

        public float Range
        {
            get { return range; }
            set { range = value; }
        }

        void Update()
        {
            if (GameManager.I != null && GameManager.I.IsOver) return;

            _timer += Time.deltaTime;
            if (_timer < interval) return;
            _timer = 0f;

            var target = FindNearest();
            if (target != null) Fire(target);
        }

        Enemy FindNearest()
        {
            // L0 朴素实现：每次开火全量扫描 + 数组分配
            var all = FindObjectsOfType<Enemy>();
            Enemy best = null;
            float bestSqr = range * range;
            Vector2 self = transform.position;

            for (int i = 0; i < all.Length; i++)
            {
                float sqr = ((Vector2)all[i].transform.position - self).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = all[i];
                }
            }
            return best;
        }

        void Fire(Enemy target)
        {
            if (bulletPrefab == null)
            {
                Debug.LogError("[Overrun] AutoWeapon 的 bulletPrefab 没有赋值");
                return;
            }

            Vector3 origin = muzzle != null ? muzzle.position : transform.position;
            var go = Instantiate(bulletPrefab, origin, Quaternion.identity);
            var bullet = go.GetComponent<Bullet>();
            if (bullet != null) bullet.Setup(target, bulletDamage, bulletSpeed);
        }
    }
}
