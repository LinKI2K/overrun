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
        [SerializeField] IntroNoteGuide introGuide;   // 首局引导（可空：未挂载时直接开局）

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
            if (ShouldPlayIntro())
            {
                // 引导期间禁用开始按钮防连点；引导结束直接 LoadScene 离开本场景
                if (startButton != null) startButton.interactable = false;
                introGuide.Play();
                return;
            }
            SceneManager.LoadScene("Main");
        }

        /// <summary>首局引导只在该存档从未完整结算过一局（runs==0）时播；重开/回菜单不重播。</summary>
        public bool ShouldPlayIntro()
        {
            return introGuide != null && (introGuide.DebugAlwaysShow || SaveService.Load().runs <= 0);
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
