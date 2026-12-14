using UnityEngine;

namespace Overrun
{
    /// <summary>
    /// L0 调试 HUD。用 IMGUI 是为了零配置，但要注意：字符串每帧拼接会产生 GC，
    /// 所以这里按 4Hz 缓存文本，避免污染 GC Alloc 的测量数据。
    /// </summary>
    public class HUD : MonoBehaviour
    {
        GUIStyle _style;
        GUIStyle _center;

        float _fps;
        float _acc;
        int _frames;
        float _textTimer;

        string _line1 = "";
        string _line2 = "";

        void Update()
        {
            _acc += Time.unscaledDeltaTime;
            _frames++;
            if (_acc >= 0.25f)
            {
                _fps = _frames / _acc;
                _acc = 0f;
                _frames = 0;
            }

            _textTimer -= Time.deltaTime;
            if (_textTimer > 0f) return;
            _textTimer = 0.25f;

            var gm = GameManager.I;
            if (gm == null || gm.Player == null) return;

            _line1 = string.Format("HP {0:0}    KILL {1}", gm.Player.Hp, gm.Kills);
            _line2 = string.Format("ENEMY {0}    FPS {1:0}", Enemy.Alive, _fps);
        }

        void OnGUI()
        {
            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label) { fontSize = 16 };
                _style.normal.textColor = Color.white;
                _center = new GUIStyle(_style) { fontSize = 28, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            }

            GUI.Label(new Rect(12f, 10f, 600f, 26f), _line1, _style);
            GUI.Label(new Rect(12f, 34f, 600f, 26f), _line2, _style);
            GUI.Label(new Rect(12f, Screen.height - 34f, 760f, 26f), "WASD 移动 · 自动攻击 · F2 加敌 · R 死亡重开 / 通关返回", _style);

            var gm = GameManager.I;
            if (gm != null && gm.IsOver)
            {
                string result = gm.RunCompleted
                    ? "RUN COMPLETE  ——  按 R 返回开始界面"
                    : "YOU DIED  ——  按 R 从第一波重开";
                GUI.Label(new Rect(0f, Screen.height * 0.5f - 30f, Screen.width, 60f), result, _center);
            }
        }
    }
}
