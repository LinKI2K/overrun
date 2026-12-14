using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Overrun
{
    /// <summary>
    /// Main 场景的 UGUI 状态控制器。
    /// 界面内容都在 Canvas 下手动摆放，这里只负责状态切换与文本刷新。
    /// </summary>
    public class MainUIController : MonoBehaviour
    {
        [Header("引用")]
        [SerializeField] WaveDirector waveDirector;
        [SerializeField] GameManager gameManager;

        [Header("面板")]
        [SerializeField] GameObject hudPanel;
        [SerializeField] GameObject cardSelectPanel;
        [SerializeField] GameObject pausePanel;
        [SerializeField] GameObject resultPanel;

        [Header("HUD 文本")]
        [SerializeField] Text statsText;
        [SerializeField] Text waveText;
        [SerializeField] Text eventText;

        [Header("卡片")]
        [SerializeField] CardSlotView[] cardSlots;

        [Header("结算")]
        [SerializeField] Text resultText;

        [Header("按钮")]
        [SerializeField] Button pauseButton;
        [SerializeField] Button resumeButton;
        [SerializeField] Button restartButton;
        [SerializeField] Button startMenuButton;

        bool _paused;
        float _fps;
        float _fpsAcc;
        int _fpsFrames;
        float _statsTimer;

        void Awake()
        {
            if (waveDirector == null) waveDirector = FindObjectOfType<WaveDirector>();
            if (gameManager == null) gameManager = FindObjectOfType<GameManager>();

            if (pauseButton != null) pauseButton.onClick.AddListener(TogglePause);
            if (resumeButton != null) resumeButton.onClick.AddListener(Resume);
            if (restartButton != null) restartButton.onClick.AddListener(Restart);
            if (startMenuButton != null) startMenuButton.onClick.AddListener(ReturnToStart);

            if (cardSlots != null)
            {
                for (int i = 0; i < cardSlots.Length; i++)
                    if (cardSlots[i] != null) cardSlots[i].Clicked += OnCardClicked;
            }
        }

        void OnDestroy()
        {
            if (pauseButton != null) pauseButton.onClick.RemoveListener(TogglePause);
            if (resumeButton != null) resumeButton.onClick.RemoveListener(Resume);
            if (restartButton != null) restartButton.onClick.RemoveListener(Restart);
            if (startMenuButton != null) startMenuButton.onClick.RemoveListener(ReturnToStart);

            if (cardSlots != null)
            {
                for (int i = 0; i < cardSlots.Length; i++)
                    if (cardSlots[i] != null) cardSlots[i].Clicked -= OnCardClicked;
            }
        }

        void Update()
        {
            _fpsAcc += Time.unscaledDeltaTime;
            _fpsFrames++;
            if (_fpsAcc >= 0.25f)
            {
                _fps = _fpsFrames / _fpsAcc;
                _fpsAcc = 0f;
                _fpsFrames = 0;
            }

            _statsTimer -= Time.unscaledDeltaTime;
            if (_statsTimer <= 0f)
            {
                _statsTimer = 0.25f;
                RefreshStats();
                RefreshPanels();
            }

            if (eventText != null && waveDirector != null)
            {
                eventText.text = waveDirector.EventText;
                var color = eventText.color;
                color.a = waveDirector.EventAlpha;
                eventText.color = color;
            }

            if (Input.GetKeyDown(KeyCode.Escape) && CanPause())
                TogglePause();

            if (waveDirector != null && waveDirector.IsCardSelect)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1)) TryPickCard(0);
                if (Input.GetKeyDown(KeyCode.Alpha2)) TryPickCard(1);
                if (Input.GetKeyDown(KeyCode.Alpha3)) TryPickCard(2);
            }
        }

        void RefreshStats()
        {
            if (gameManager == null) return;
            var player = gameManager.Player;

            if (statsText != null)
                statsText.text = player != null
                    ? string.Format("HP {0:0}    KILL {1}\nENEMY {2}    FPS {3:0}",
                        player.Hp, gameManager.Kills, Enemy.Alive, _fps)
                    : string.Format("KILL {0}\nENEMY {1}    FPS {2:0}",
                        gameManager.Kills, Enemy.Alive, _fps);

            if (waveText != null && waveDirector != null)
                waveText.text = string.Format("第 {0} 波    {1:0.0}s",
                    waveDirector.WaveNumber, waveDirector.WaveTimeLeft);
        }

        void RefreshPanels()
        {
            bool isOver = gameManager != null && gameManager.IsOver;
            bool isCardSelect = waveDirector != null && waveDirector.IsCardSelect;

            SetActiveIfChanged(hudPanel, !isOver);
            SetActiveIfChanged(cardSelectPanel, isCardSelect && !isOver);
            SetActiveIfChanged(pausePanel, _paused && !isOver);
            SetActiveIfChanged(resultPanel, isOver);

            if (isCardSelect && !isOver && waveDirector != null && cardSlots != null)
            {
                for (int i = 0; i < cardSlots.Length; i++)
                    if (cardSlots[i] != null) cardSlots[i].SetData(waveDirector.GetOffer(i), i);
            }

            if (isOver && resultText != null && gameManager != null)
            {
                resultText.text = gameManager.RunCompleted
                    ? "三波完成\n按 R 返回开始界面"
                    : "玩家死亡\n按 R 从第一波重开";
            }
        }

        static void SetActiveIfChanged(GameObject go, bool active)
        {
            if (go != null && go.activeSelf != active) go.SetActive(active);
        }

        bool CanPause()
        {
            if (_paused) return false;
            if (gameManager != null && gameManager.IsOver) return false;
            return waveDirector == null || !waveDirector.IsCardSelect;
        }

        void TogglePause()
        {
            if (_paused) Resume();
            else Pause();
        }

        void Pause()
        {
            if (!CanPause()) return;
            _paused = true;
            Time.timeScale = 0f;
            RefreshPanels();
        }

        void Resume()
        {
            if (!_paused) return;
            _paused = false;
            Time.timeScale = waveDirector != null && waveDirector.IsCardSelect ? 0f : 1f;
            RefreshPanels();
        }

        void Restart()
        {
            _paused = false;
            if (gameManager != null) gameManager.Restart();
            RefreshPanels();
        }

        void ReturnToStart()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("StartScene");
        }

        void OnCardClicked(int index)
        {
            TryPickCard(index);
        }

        void TryPickCard(int index)
        {
            if (waveDirector == null || !waveDirector.IsCardSelect) return;
            waveDirector.PickCard(index);
            RefreshPanels();
        }
    }
}
