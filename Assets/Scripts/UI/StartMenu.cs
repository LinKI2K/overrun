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
        [SerializeField] Text saveSummaryText;

        void Awake()
        {
            // 从死亡/通关结算切回开始场景时，timeScale 仍然是 0。
            Time.timeScale = 1f;
            if (startButton != null)
                startButton.onClick.AddListener(StartGame);
            RefreshSaveSummary();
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

        void RefreshSaveSummary()
        {
            if (saveSummaryText == null) return;

            var data = SaveService.Load();
            if (data.runs <= 0)
            {
                saveSummaryText.text = "还没有存档记录";
                return;
            }

            saveSummaryText.text = string.Format(
                "累计 {0} 局 · 总击杀 {1} · 最高波 {2} · 最佳评级 {3} · 最佳存活 {4:0}s",
                data.runs, data.totalKills, data.bestWave, data.bestRating, data.bestSeconds);
        }
    }
}
