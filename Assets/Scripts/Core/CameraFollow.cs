using UnityEngine;

namespace Overrun
{
    /// <summary>
    /// 相机平滑跟随角色，并把视野限制在背景场地内。
    /// 背景必须是世界坐标下的 SpriteRenderer，而不是 UI。
    /// 受击时由 HitFeedbackSystem 调用 AddShake 叠加短促衰减抖动，
    /// 抖动偏移不参与 SmoothDamp，避免污染平滑速度。
    /// </summary>
    public class CameraFollow : MonoBehaviour
    {
        [Header("引用")]
        [SerializeField] Transform target;
        [SerializeField] SpriteRenderer background;

        [Header("跟随")]
        [SerializeField] float smoothTime = 0.12f;

        static CameraFollow _current;
        static float _shakeLeft;
        static float _shakeDuration;
        static float _shakeAmplitude;
        static Vector3 _shakeOffset;

        Vector3 _velocity;

        void Awake()
        {
            _current = this;

            if (target == null)
            {
                var player = FindObjectOfType<PlayerController>();
                if (player != null) target = player.transform;
            }

            if (background == null)
            {
                var bg = GameObject.Find("ArenaBackground");
                if (bg != null) background = bg.GetComponent<SpriteRenderer>();
            }
        }

        void OnDestroy()
        {
            if (_current == this) _current = null;
        }

        /// <summary>叠加一次受击抖动；用确定性正弦而非 Random，零分配。</summary>
        public static void AddShake(float duration, float amplitude)
        {
            if (_current == null) return;
            _shakeDuration = Mathf.Max(0.01f, duration);
            _shakeLeft = _shakeDuration;
            _shakeAmplitude = amplitude;
        }

        public static void ResetShake()
        {
            _shakeLeft = 0f;
            _shakeOffset = Vector3.zero;
        }

        void LateUpdate()
        {
            if (target == null) return;

            var cam = GetComponent<Camera>();
            if (cam == null) return;

            if (_shakeLeft > 0f)
            {
                _shakeLeft = Mathf.Max(0f, _shakeLeft - Time.deltaTime);
                float k = _shakeLeft / _shakeDuration;
                float amp = _shakeAmplitude * k * k;
                float t = Time.realtimeSinceStartup;
                _shakeOffset = new Vector3(Mathf.Sin(t * 71f) * amp, Mathf.Cos(t * 97f) * amp, 0f);
            }
            else
            {
                _shakeOffset = Vector3.zero;
            }

            var camPos = transform.position;
            var current = camPos - _shakeOffset;
            var desired = target.position;

            if (background != null)
            {
                var extents = background.bounds.extents;
                var half = new Vector2(
                    cam.orthographicSize * cam.aspect,
                    cam.orthographicSize
                );

                desired.x = Mathf.Clamp(desired.x, -extents.x + half.x, extents.x - half.x);
                desired.y = Mathf.Clamp(desired.y, -extents.y + half.y, extents.y - half.y);
            }

            var next = Vector3.SmoothDamp(
                new Vector3(current.x, current.y, 0f),
                new Vector3(desired.x, desired.y, 0f),
                ref _velocity,
                smoothTime,
                Mathf.Infinity,
                Time.deltaTime
            );

            transform.position = new Vector3(next.x + _shakeOffset.x, next.y + _shakeOffset.y, camPos.z);
        }
    }
}
