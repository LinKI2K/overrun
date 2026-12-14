using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Overrun
{
    /// <summary>
    /// 开始界面交互控制器。
    /// 所有可见内容都在 StartScene 的 Canvas 中编辑，这里只负责按钮点击后进入游戏。
    /// </summary>
    public class StartMenu : MonoBehaviour
    {
        [SerializeField] Button startButton;

        void Awake()
        {
            // 从死亡/通关结算切回开始场景时，timeScale 仍然是 0。
            Time.timeScale = 1f;
            if (startButton != null)
                startButton.onClick.AddListener(StartGame);
        }

        void OnDestroy()
        {
            if (startButton != null)
                startButton.onClick.RemoveListener(StartGame);
        }

        public void StartGame()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("Main");
        }
    }
}
