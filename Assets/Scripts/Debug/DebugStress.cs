using UnityEngine;
using UnityEngine.SceneManagement;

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

            // 选卡与战斗阶段忽略 R；只有死亡或通关后的结算界面才响应。
            if (Input.GetKeyDown(KeyCode.R) && GameManager.I != null && GameManager.I.IsOver)
            {
                if (GameManager.I.RunCompleted)
                    SceneManager.LoadScene("StartScene");
                else
                    GameManager.I.Restart();
            }
        }
    }
}
