using UnityEngine;

namespace Overrun
{
    /// <summary>
    /// 开始界面标题的待机摆动：围绕 RectTransform 自身中心点左右旋转。
    /// 只挂在 StartScene 的标题对象上，场景卸载后随对象自动销毁。
    /// </summary>
    public class TitleIdleSway : MonoBehaviour
    {
        [Header("摆动参数")]
        [SerializeField, Range(0f, 45f)] float swingAngle = 15f;
        [SerializeField, Min(0.2f)] float cycleSeconds = 2.4f;

        RectTransform _rect;
        float _phase;

        void Awake()
        {
            _rect = GetComponent<RectTransform>();
        }

        void Update()
        {
            if (_rect == null) return;

            _phase += Time.unscaledDeltaTime / Mathf.Max(0.2f, cycleSeconds);
            float angle = Mathf.Sin(_phase * Mathf.PI * 2f) * swingAngle;
            _rect.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        void OnDisable()
        {
            if (_rect != null)
                _rect.localRotation = Quaternion.identity;
        }
    }
}
