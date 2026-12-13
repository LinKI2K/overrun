using UnityEngine;

namespace Overrun
{
    /// <summary>
    /// 压测用快捷键：F2 一次性加 100 敌人，用来观察帧时随实体数的变化。
    /// </summary>
    public class DebugStress : MonoBehaviour
    {
        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F2))
            {
                if (GameManager.I != null && GameManager.I.Spawner != null)
                    for (int i = 0; i < 100; i++) GameManager.I.Spawner.SpawnOne();
            }

            if (Input.GetKeyDown(KeyCode.R) && GameManager.I != null)
                GameManager.I.Restart();
        }
    }
}
