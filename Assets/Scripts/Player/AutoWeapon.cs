using System.Collections.Generic;
using UnityEngine;

namespace Overrun
{
    /// <summary>
    /// 自动索敌开火 + 子弹对象池。
    /// L1 改动：
    ///   1. 索敌不再 FindObjectsOfType（每次都会分配新数组），改为遍历 EntityRegistry；
    ///   2. 子弹不再 Instantiate/Destroy，改为池复用；
    ///   3. 索敌结果缓存为「最近目标」，找不到目标时不产生任何分配。
    /// </summary>
    public class AutoWeapon : MonoBehaviour
    {
        [Header("弹药")]
        [SerializeField] GameObject bulletPrefab;
        [SerializeField] Transform muzzle;

        [Header("配置")]
        [SerializeField] WeaponConfig config;

        [Header("参数（运行期工作副本，初始值来自配置）")]
        [SerializeField] float range = 7f;
        [SerializeField] float interval = 0.12f;
        [SerializeField] float bulletDamage = 6f;
        [SerializeField] float bulletSpeed = 14f;

        void Awake()
        {
            ApplyConfig();
        }

        /// <summary>把配置写进运行期字段。词条系统之后改的是这些字段，不动原始资产。</summary>
        public void ApplyConfig()
        {
            if (config == null) return;
            range = config.range;
            interval = config.interval;
            bulletDamage = config.bulletDamage;
            bulletSpeed = config.bulletSpeed;
        }

        readonly Stack<Bullet> _free = new Stack<Bullet>(512);
        readonly List<Bullet> _active = new List<Bullet>(512);

        float _timer;

        public float Range
        {
            get { return range; }
            set { range = value; }
        }

        /// <summary>重开时从配置还原所有运行期属性，清除上一局补给卡的加成。</summary>
        public void ResetRuntimeModifiers()
        {
            ApplyConfig();
            _timer = 0f;
        }

        // —— 战前补给卡的接口：改的是运行期字段，不动配置资产 ——
        public void MultiplyDamage(float mul) { bulletDamage *= Mathf.Max(0f, mul); }
        public void MultiplyRange(float mul) { range *= Mathf.Max(0f, mul); }

        /// <summary>mul = 1.2 表示射速提升 20%，即间隔除以 1.2。</summary>
        public void MultiplyFireRate(float mul)
        {
            interval = Mathf.Max(0.04f, interval / Mathf.Max(0.01f, mul));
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
            var list = EntityRegistry.Enemies;
            Enemy best = null;
            float bestSqr = range * range;
            Vector2 self = transform.position;

            for (int i = 0; i < list.Count; i++)
            {
                var enemy = list[i];
                if (enemy == null) continue;

                float sqr = ((Vector2)enemy.transform.position - self).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = enemy;
                }
            }
            return best;
        }

        void Fire(Enemy target)
        {
            var bullet = GetBullet();
            if (bullet == null) return;

            Vector3 origin = muzzle != null ? muzzle.position : transform.position;
            bullet.transform.position = origin;
            bullet.Setup(target, bulletDamage, bulletSpeed, this);
            if (SfxSystem.I != null) SfxSystem.I.PlayShoot();
        }

        Bullet GetBullet()
        {
            Bullet bullet = _free.Count > 0 ? _free.Pop() : CreateBullet();
            if (bullet == null) return null;

            bullet.gameObject.SetActive(true);
            _active.Add(bullet);
            return bullet;
        }

        public void Release(Bullet bullet)
        {
            if (bullet == null) return;
            bullet.gameObject.SetActive(false);
            _active.Remove(bullet);
            _free.Push(bullet);
        }

        /// <summary>清场：把飞行中的子弹全部归还池子。</summary>
        public void ReleaseAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--) Release(_active[i]);
        }

        Bullet CreateBullet()
        {
            if (bulletPrefab == null)
            {
                Debug.LogError("[Overrun] AutoWeapon 的 bulletPrefab 没有赋值");
                return null;
            }

            // 不挂在玩家下面：玩家有 0.7 缩放，会连带缩放子弹
            var go = Instantiate(bulletPrefab);
            return go.GetComponent<Bullet>();
        }
    }
}
