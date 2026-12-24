using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Overrun
{
    /// <summary>
    /// 受击圈调试工具（仅编辑器生效，打包不含）：
    /// Scene 视图实时画出三层圈——黄圈=玩家受击圈、红圈=每只敌人受击圈、绿圈=接触触发圈（敌人中心进入即扣血）。
    /// 热键：F6 在鼠标位置生成一只基础怪；F7 清场（敌人+飞行子弹）；F8 开关自动武器。
    /// 调碰撞框时配合 Inspector 的 Debug 模式看 Player.Hp 实时值。
    /// </summary>
    public class HitRangeDebugger : MonoBehaviour
    {
#if UNITY_EDITOR
        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F6)) SpawnEnemyAtMouse();
            if (Input.GetKeyDown(KeyCode.F7)) ClearArena();
            if (Input.GetKeyDown(KeyCode.F8)) ToggleWeapon();
        }

        void SpawnEnemyAtMouse()
        {
            var gm = GameManager.I;
            var sp = gm != null ? gm.Spawner : null;
            var cam = Camera.main;
            if (sp == null || cam == null) return;
            var mouse = Input.mousePosition;
            var world = cam.ScreenToWorldPoint(new Vector3(mouse.x, mouse.y, -cam.transform.position.z));
            world.z = 0f;
            sp.SpawnAt(world);
        }

        void ClearArena()
        {
            var gm = GameManager.I;
            if (gm == null) return;
            gm.Spawner.ReleaseAll();
            gm.Weapon.ReleaseAll();
        }

        void ToggleWeapon()
        {
            var gm = GameManager.I;
            if (gm == null || gm.Weapon == null) return;
            gm.Weapon.enabled = !gm.Weapon.enabled;
            Debug.Log("[HitRangeDebugger] AutoWeapon " + (gm.Weapon.enabled ? "ON" : "OFF"));
        }

        void OnDrawGizmos()
        {
            if (!Application.isPlaying) return;
            var pc = GetComponent<PlayerController>();
            if (pc == null) return;

            Vector2 center = pc.HitCenter;

            // 玩家受击圈（黄）
            Gizmos.color = new Color(1f, 0.92f, 0.2f, 0.9f);
            Gizmos.DrawWireSphere(center, pc.HitRadius);

            // 每只敌人的受击圈（红），并取最大值画接触触发圈（绿）
            var list = EntityRegistry.Enemies;
            float maxContact = 0f;
            for (int i = 0; i < list.Count; i++)
            {
                var e = list[i];
                if (e == null || !e.gameObject.activeInHierarchy) continue;
                float r = e.Config != null ? e.Config.contactRadius : 1.05f;
                if (r > maxContact) maxContact = r;
                Gizmos.color = new Color(1f, 0.25f, 0.35f, 0.8f);
                Gizmos.DrawWireSphere(e.transform.position, r);
            }
            if (maxContact > 0f)
            {
                Gizmos.color = new Color(0.2f, 1f, 0.6f, 0.85f);
                Gizmos.DrawWireSphere(center, pc.HitRadius + maxContact);
            }
        }
#endif
    }
}
